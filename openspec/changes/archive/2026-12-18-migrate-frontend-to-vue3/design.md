# Design

## Context

Сейчас фронтенд BeOK — один файл `app.js` (~665 строк) с ручным DOM-рендерингом (`querySelector`, `createElement`, `render*()`), глобальным объектом `state` и обработчиками `addEventListener`. Он вызывает ASP.NET Core API (`/api/energy-events`, `/api/energy-insights`, `/api/recovery-plan`, `/api/recovery-checkins`) и не содержит доменных расчётов — это уже тонкий клиент. `index.html` содержит разметку, `styles.css` — стили. `server.mjs` раздаёт статику из корня репозитория и проксирует `/api` на `API_URL`.

Цели change'а: перевести UI на Vue 3 (Vite + SFC + TypeScript + Pinia), сохранив поведение и тонкий клиент, и выбрать способ раздачи собранной статики.

## Goals / Non-Goals

**Goals:**

- Компонентная модель Vue 3 SFC с типизацией (TypeScript) и состоянием в Pinia.
- Сохранить точное поведение: список событий, формы, диапазоны, сводка периода, паттерны, quick wins, действия, план восстановления, check-in и их статусы/ошибки.
- Сохранить тонкий клиент: никаких доменных расчётов на клиенте, только вызов API и рендер.
- Встроить Vite-сборку в Docker (`npm ci && npm run build` → `dist/`) и dev-режим.
- Оставить same-origin `/api` через `server.mjs` и loopback-границу.
- Сохранить работающий backend и 55 C#-тестов.

**Non-Goals:**

- Не менять API-контракты и backend.
- Не добавлять роутинг/несколько страниц, SSR/SSG.
- Не внедрять продуктовые экраны из `define-burnout-foundation-assessment` / `define-burnout-health-signals`.
- Не убирать Node.js из runtime (в рамках этого change'а не переходим на раздачу статики из ASP.NET Core).
- Не вводить Pinia-персистентность в браузере (источник истины — сервер).
- Не менять стили визуально (переносим `styles.css` как есть, максимум минимальные правки под компоненты).

## Decisions

1. **Стек: Vue 3 + Vite + SFC + TypeScript + Pinia.** Vite — стандартный инструмент сборки Vue 3; SFC дают предсказуемую структуру `script setup`/`template`/`style`. TypeScript выбран для соответствия типизированному C#-backend и ловли ошибок контрактов API. Pinia — стандартный стейт-менеджер Vue 3, заменяет глобальный `state` и `render*()`.

2. **Раздача статики — Вариант A.** `vite build` собирает в `dist/`. `server.mjs` раздаёт файлы из `dist/` и сохраняет proxy `/api` на `API_URL` (в Compose — `http://api:8080`). Dev-режим: `vite dev` с `server.proxy['/api']` на API. Альтернатива B (раздача статики из ASP.NET Core) отклонена: она смешивает роли web и API, меняет порты/Compose и расходится с целевой схемой Nginx/ingress, где статика отделена от API. A сохраняет разделение ролей и минимально меняет инфраструктуру.

   SPA-fallback: для GET/HEAD-запросов к путям без extension, не найденных в `dist/`, отдаём `dist/index.html` (нужно для будущего client-side роутинга и прямых заходов). Для `/api` fallback не применяется. Обязателен защитный `path.relative`-чек (как было) и MIME-типы для JS/CSS/SVG/шрифтов/картинок.

3. **Структура `src/`.**
   - `src/main.ts` — создание приложения, `createPinia()`, монтирование `App.vue`.
   - `src/App.vue` — компоновка секций (header, журнал, инсайты, действия, восстановление, check-in, footer).
   - `src/api/client.ts` — единая функция `send()` с обработкой 204, `problem+json`/`errors` и сетевых ошибок (как в `app.js`).
   - `src/api/types.ts` — типы `EnergyEvent`, `EnergyEventKind`, `EnergyInsights`, `RecoveryPlan`, `RecoveryCheckIn`, `CreateCheckInResponse` и т.п.
   - `src/stores/energy.ts` — события + инсайты, действия `refreshEnergy`, `addEvent`, `removeEvent`.
   - `src/stores/recovery.ts` — план + check-in, действия `refreshRecovery`, `savePlan`, `submitCheckIn`.
   - `src/components/EventForm.vue`, `JournalList.vue`, `PeriodSummary.vue`, `InsightsSection.vue` (подкомпоненты: MetricList/QuickWins/ActionsList), `RecoveryPlanForm.vue`, `RecoveryPlanCard.vue`, `CheckInForm.vue`.
   - `src/lib/format.ts` — `formatDate`, `formatPeriod`, `formatNumber`, `pluralizeRecords`, `pluralizeOccurrences`, `parseMultilineList` (чисто презентационные хелперы, не доменные расчёты).
   - `styles.css` переносится в `src/styles.css` и импортируется из `main.ts` (или остаётся в `index.html` — выбираем импорт, чтобы Vite включил его в бандл).

4. **Типизация API.** Запросы и ответы типизированы; `send<T>()` возвращает `Promise<T | null>`. Ошибки разбираются в `Error` с сообщением из `problem.errors` (flat) → `problem.title` → generic `Сервер вернул ошибку N.`, сеть → `Не удалось связаться с сервером…` — текст и логика один-в-один с текущим `app.js`.

5. **Поведение форм.** Сохраняем:
   - переключатель `drainer`/`restorer` (`aria-pressed`), скрытие/дизаблы поля `effort` для `drainer`, подсказки `datalist` по виду, текст кнопки и `form-note`;
   - диапазоны `impact`/`effort`/`energy`/`stress` с выводом `N / 5`;
   - сообщения-статусы с автоочисткой (3.5–4 с) — реализуем через локальный таймер в компоненте;
   - блокировку полей на время отправки (`busy`);
   - сортировку журнала по `createdAt` убыв. и показ последних 12 с примечанием, если больше;
   - `aria-live`/`role="status"` где были.

6. **Сборка и Docker.** `Dockerfile` — multi-stage: `node:22-alpine AS build` выполняет `npm ci` и `npm run build`; `node:22-alpine AS runtime` копирует `dist/` и `server.mjs`, `USER node`, `CMD ["node","server.mjs"]`. `compose.yaml` почти не меняется (healthcheck тем же `fetch('/')`). `.dockerignore` исключает `node_modules`, `dist`, `.git`.

7. **Dev-режим.** `vite.config.ts` задаёт `server.proxy['/api']` → `process.env.API_URL ?? 'http://127.0.0.1:5080'`, порт dev по умолчанию 5173. В `README` описываем `npm install`, `npm run dev`, `npm run build`, `npm run preview`.

8. **Удаляемое.** `app.js` удаляется (логика распределена по SFC/сторам). `index.html` превращается в Vite-шаблон. Убеждаемся, что old-модули (`energy.mjs`, `api.mjs`) уже удалены (да, перенесены на C#).

## Risks / Trade-offs

- **Добавляется Node build-стадия и `node_modules`.** Docker-образ собирается дольше; смягчаем через `.dockerignore` и отдельные cache-friendly `COPY package*.json` + `npm ci`.
- **SPA-fallback может замаскировать 404 ассетов.** Решение: fallback только для путей без file-extension; запросы с расширением, отсутствующие в `dist/`, отдают 404.
- **Перенос ~665 строк рендера на компоненты — риск регрессий UX.** Смягчаем ручной проверкой всех форм и сценариев (создание/удаление события, план, check-in, ошибки API) и сохранением текстов/атрибутов один-в-один.
- **Дублирование proxy в `server.mjs` и `vite.config.ts`.** Приемлемо: один для runtime, другой для dev; оба описаны в docs.
- **TypeScript-типы API могут разойтись с C# DTO.** Смягчаем тем, что типы пишем по фактическим JSON-ответам и интеграционным тестам; при расхождении правим `types.ts`.

## Compatibility

- Контракты API и JSON-поля не меняются; фронт продолжает вызывать те же пути и статусы.
- `server.mjs` сохраняет контракт переменных окружения `HOST`, `PORT` (4173), `API_URL` (default `http://127.0.0.1:5080`) и прокси-поведение `/api` (GET/POST/DELETE, 405 для прочих, 502 при недоступности API).
- Compose-порты (`127.0.0.1:4173` frontend, `127.0.0.1:5080` API) и healthchecks не меняются.
- `dotnet test BeOk.slnx` не затрагивается; backend-контракты стабильны.
