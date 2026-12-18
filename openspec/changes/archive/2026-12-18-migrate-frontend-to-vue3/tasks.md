# Tasks

## 1. Vite-каркас и зависимости

- [x] 1.1 Добавить `package.json` с `vue`, `pinia` и dev-зависимостями `vite`, `@vitejs/plugin-vue`, `typescript`, `vue-tsc`; скрипты `dev`, `build`, `preview`, `typecheck`.
- [x] 1.2 Добавить `vite.config.ts` с плагином Vue и `server.proxy['/api']` → `process.env.API_URL ?? 'http://127.0.0.1:5080'`.
- [x] 1.3 Добавить `tsconfig.json` (+ `tsconfig.node.json` при необходимости), `env.d.ts` для `*.vue` и `import.meta.env`.
- [x] 1.4 Преобразовать `index.html` в Vite-шаблон (`<div id="app">`, `<script type="module" src="/src/main.ts">`, убрать прямые ссылки на `app.js`/`styles.css`).

## 2. API-клиент и типы

- [x] 2.1 Создать `src/api/types.ts` с типами доменных DTO (`EnergyEventKind`, `EnergyEvent`, `EnergyInsights`, `RecoveryPlan`, `RecoveryCheckIn`, ответы).
- [x] 2.2 Создать `src/api/client.ts` с `send<T>()`: обработка 204, `problem+json`/`errors`, сетевых ошибок; функции `loadEnergyEvents`, `createEnergyEvent`, `deleteEnergyEvent`, `loadInsights`, `loadRecoveryPlan`, `createRecoveryPlan`, `loadCheckIns`, `createCheckIn`.
- [x] 2.3 Создать `src/lib/format.ts`: `formatDate`, `formatPeriod`, `formatNumber`, `pluralizeRecords`, `pluralizeOccurrences`, `parseMultilineList`.

## 3. Pinia-сторы

- [x] 3.1 Создать `src/stores/energy.ts`: состояние `events`, `insights`; действия `refreshEnergy`, `addEvent`, `removeEvent`.
- [x] 3.2 Создать `src/stores/recovery.ts`: состояние `plan`, `checkIns`; действия `refreshRecovery`, `savePlan`, `submitCheckIn`.
- [x] 3.3 Убедиться, что сторы не содержат доменных расчётов (только вызовы API и хранение ответов).

## 4. Компоненты Vue

- [x] 4.1 Создать `src/main.ts` (createApp + createPinia) и `src/App.vue` с компоновкой секций и загрузкой данных при открытии.
- [x] 4.2 Реализовать `PeriodSummary.vue` (период и счётчики/среднее влияние).
- [x] 4.3 Реализовать `EventForm.vue`: переключатель вида, datalist по виду, диапазоны, скрытие/дизабл effort, busy-состояние, статусы.
- [x] 4.4 Реализовать `JournalList.vue`: сортировка по `createdAt`, последние 12, удаление, empty-state.
- [x] 4.5 Реализовать секцию инсайтов: `MetricList.vue`, `QuickWins.vue`, `ActionsList.vue` и обёртку `InsightsSection.vue`.
- [x] 4.6 Реализовать `RecoveryPlanForm.vue`, `RecoveryPlanCard.vue` (пустое/активное состояние, `dailyAdjustment.note`, `loadScore`).
- [x] 4.7 Реализовать `CheckInForm.vue`: диапазоны энергии/стресса, выбор прогресса, чекбокс перегруза, статус и ошибки.
- [x] 4.8 Перенести `styles.css` в `src/styles.css` и импортировать из `main.ts` (визуально ничего не менять).

## 5. server.mjs и раздача статики (Вариант A)

- [x] 5.1 Переключить корень статики `server.mjs` на `dist/`.
- [x] 5.2 Добавить SPA-fallback на `dist/index.html` для GET/HEAD без extension (кроме `/api`); сохранить защиту от path traversal и proxy `/api`.
- [x] 5.3 Расширить MIME-типы (html, css, js, json, svg, png, jpg, ico, woff2 и т.п.).

## 6. Docker и Compose

- [x] 6.1 Переписать `Dockerfile` в multi-stage: build (`npm ci && npm run build`) → runtime (`dist/` + `server.mjs`), `USER node`, `CMD ["node","server.mjs"]`.
- [x] 6.2 Добавить `.dockerignore` (`node_modules`, `dist`, `.git`, и прочее лишнее).
- [x] 6.3 Проверить, что `compose.yaml` не требует изменений (порты, healthchecks, `API_URL`).

## 7. Документация

- [x] 7.1 Обновить `README.md`: команды `npm install`/`npm run dev`/`npm run build`/`npm run preview`, dev-proxy, сборка через Docker.
- [x] 7.2 Обновить `docs/architecture.md`, `docs/architecture-overview.md`, `docs/architecture-mvp.md` (стек frontend, статика из `dist/`).
- [x] 7.3 Обновить `AGENTS.md` (Vue 3 + Vite + TS + Pinia, команды сборки).

## 8. Проверка

- [x] 8.1 Запустить `npm install`, `npm run typecheck` и `npm run build` — сборка успешна, `dist/` сформирован.
- [x] 8.2 Запустить `node server.mjs` и проверить: `/` отдаёт `index.html`, `/api/*` проксируется, SPA-fallback работает, `/api/...` отсутствующий ассет отдаёт 404.
- [x] 8.3 Проверить сценарии вручную: создание/удаление события, инсайты, сохранение плана, check-in, ошибки API.
- [x] 8.4 Убедиться, что `dotnet test BeOk.slnx` по-прежнему проходит (55 passed).
