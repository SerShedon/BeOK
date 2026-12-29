# BeOK — wellbeing-приложение и архитектурный кейс

BeOK — pet-проект о том, как развивать продукт от локального MVP к обоснованной целевой архитектуре. В репозитории можно посмотреть как работающий прототип, так и требования, OpenSpec/SDD-процесс, C4-представления и технические компромиссы.

## Две версии интерфейса

По умолчанию открывается RPG v2. В меню доступны «Сегодня», «Дневник», «Неделя», «План» и «Опросы». На телефоне разделы находятся внизу, на широком экране слева. В «Дневнике» кнопка «Действия» раскрывает правку, повтор и удаление записи.

Ссылка «Классика v1» открывает прежний интерфейс. Чтобы всегда входить в классику, сохраните адрес с `?ui=v1`. Вернуться в RPG можно с вкладки «Сегодня» рядом с логотипом. После запуска `npm run demo` из `src/energy/frontend` доступны [RPG](http://127.0.0.1:5199/), [классика](http://127.0.0.1:5199/?ui=v1) и [прямой вход в дневник](http://127.0.0.1:5199/#diary).

Обе версии используют одну Vue-сборку, API и учётную запись. Журнал, неделя, самооценка и план общие. В v2 экран «Сегодня» загружает модуль `src/energy/frontend/v2`. После опроса доступны эффекты, квесты и опыт. Ответы сохраняются через `/api/daily-state` отдельно от отметки энергии в плане. Они не меняют нагрузку плана. Для v2 нужен обновлённый API с миграциями DailyStates, DailyRatingTimes и DeviceTimeZones. Время изменения настроения и энергии хранится отдельно. Для старых оценок без времени оно не отображается. [HTML-макет](docs/day-concept.html) остаётся самостоятельным прототипом.

> **Важно:** production-архитектура — целевое видение и предмет проектирования. Она не развёрнута и не прошла нагрузочную проверку. Текущий локальный MVP использует Vue 3 SPA как тонкий клиент, ASP.NET Core API и PostgreSQL; журнал событий, недельная аналитика, план восстановления и check-in хранятся и рассчитываются на сервере. Вход пользователя выполняется через **Keycloak** (OIDC), данные разделены по владельцу.

[Открытые продуктовые вопросы](docs/open-questions.md) — срок действия корректировки, границы дня и проверка ценности MVP.

## Интерфейс

«Сегодня» показывает до трёх последних событий текущего дня. Без плана можно сразу записать событие. План восстановления нужен, чтобы выбрать цель, отмечать ежедневные шаги и менять нагрузку. После отметки можно перейти к обновлённому плану. Для повторной отметки откройте «План». В «Дневнике» («Журнал» в классике) доступны все записи с раскрытием по 12, поиском, правкой, повтором и удалением. Правка сохраняет время события. В истории восстановления можно совместить местную дату, прогресс и перегруз. «Неделя» показывает первую рекомендацию и график количества событий за семь местных календарных дней. Выберите день, чтобы увидеть точные числа и перейти в журнал. Внизу раздела можно сравнить число записей с предыдущими семью днями. Разница доступна, когда в обоих периодах есть записи. Другие идеи и полные списки раскрываются по запросу.

Календарная дата на главной определяется устройством. Границы недельного окна и корректировку нагрузки по-прежнему рассчитывает API. [Оформление и компоненты](docs/design-tokens.md).

### Демо с тестовыми данными

[Шесть локальных профилей и результаты UX-проверки](docs/demo-ux.md). При запущенном Docker и установленных зависимостях выполните `npm run demo` из `src/energy/frontend`. Демо на [127.0.0.1:5199](http://127.0.0.1:5199/) использует отдельный временный PostgreSQL.

## Быстрый старт

### Docker (рекомендуется)

Нужны Docker Engine и Docker Compose. Из корня проекта:

```powershell
docker compose up --build -d
docker compose ps
```

Откройте <http://127.0.0.1:4173> — приложение перенаправит на страницу входа Keycloak. Локальный тестовый пользователь: **`demo` / `demo`** (роль `user`). Журнал событий, недельная аналитика, план восстановления и check-in хранятся в PostgreSQL. Просмотр логов и остановка:

```powershell
docker compose logs -f
docker compose down
```

Чтобы использовать другой локальный порт frontend, задайте `BEOK_PORT`, например `$env:BEOK_PORT=8080` перед запуском Compose. Серверный журнал сохраняется в именованном volume `beok-postgres-data`.

Для осознанного удаления локального серверного журнала выполните `docker compose down -v`, затем запустите Compose заново. Это удалит volume PostgreSQL; старые записи из browser `localStorage` в новую базу не импортируются.

### Аутентификация (Keycloak)

Compose поднимает **Keycloak** (OIDC) с realm `beok`, импортируемым из кода:

```text
keycloak/realm/beok-realm.json   # realm, клиент beok-frontend, роль user, тестовый пользователь
```

- **Приложение** — <http://127.0.0.1:4173>: вход обязателен (SPA public client + PKCE, `keycloak-js`), токен уходит в `Authorization: Bearer` при запросах к `/api`.
- **Keycloak Admin** — <http://127.0.0.1:8080> (`admin` / `admin`).
- **API** валидирует JWT (подпись, issuer, audience `beok-api`, срок) и требует роль `user`; без действующего токена доменные эндпоинты отвечают `401`, а `/health*` остаются анонимными.
- API хранит пользователей в таблице `users` (синхронизация по `sub` из Keycloak) и связывает доменные записи с владельцем (`OwnerId`): каждый пользователь видит и меняет только свои данные.
- Все первичные ключи генерируются как **UUIDv7**.
- Realm-настройки в `keycloak/realm/beok-realm.json` применяются при **первом** старте Keycloak. После правки файла пересоздайте контейнер: `docker compose rm -sf keycloak; docker compose up -d keycloak`.

Аутентификация включается флагом `Authentication:Enabled` (в `appsettings.json` — `false`, в Docker — `true`). Поэтому локальный `dotnet run` без Keycloak использует фиксированного dev-пользователя, а тесты — собственную тестовую схему. Решение и условия пересмотра — в ADR [`docs/adr/0002-authentication-keycloak.md`](docs/adr/0002-authentication-keycloak.md).

### Наблюдаемость (Grafana, Prometheus, Loki)

`docker compose up` дополнительно поднимает локальный стек наблюдаемости. Все UI-порты — только на loopback:

- **Grafana** — <http://127.0.0.1:3001> (анонимный доступ, датасорсы Prometheus + Loki, дашборд «BeOK API»: RPS, p95 latency, доля 5xx, панель логов API);
- **Prometheus** — <http://127.0.0.1:9090>.

Loki наружу не публикуется (UI у него нет): логи смотрят через Grafana, а внутри сети Grafana обращается к `http://loki:3100`.

ASP.NET Core API инструментирован через **OpenTelemetry** и экспортирует метрики (ASP.NET Core/HttpClient/runtime) и структурированные логи по OTLP в **OTel Collector**, который отдаёт метрики Prometheus и доставляет логи в Loki. Инструментация включается флагом `Observability:Enabled` (в `appsettings.json` — `false`, в `appsettings.Docker.json` — `true`), поэтому локальный `dotnet run` и тесты не требуют стека наблюдаемости.

Чтобы увидеть данные на дашборде, выполните несколько запросов к API (например, откройте приложение и добавьте событие) — метрики и логи появятся в Grafana через 10–20 секунд.

#### Как смотреть логи

У Loki **нет собственного веб-интерфейса**, поэтому логи смотрят через **Grafana**:

1. Откройте <http://127.0.0.1:3001> → **Explore** (иконка компаса в левом меню).
2. Вверху выберите датасорс **Loki**.
3. В строке запроса введите `{service_name="beok-api"}` (можно сузить: `{service_name="beok-api"} |= "error"`).
4. Нажмите **Run query** — логи API появятся с фильтрацией по сервису и времени.

Панель «API logs» на дашборде «BeOK API» делает тот же запрос. Loki не публикует порт наружу — к нему обращается только Grafana внутри сети Compose.

> **Примечание про healthcheck:** панель RPS/p95 показывает и запросы `/health/ready`, которые каждые 10 секунд дёргает Docker healthcheck API (`interval: 10s` в `compose.yaml`) — отсюда ровная «пила» ~0.1 req/s. Это не пользовательский трафик; при желании можно исключить `http_route` health-эндпоинтов в запросах дашборда.

#### Как менять дашборд и конфиги наблюдаемости

Дашборд и все конфиги хранятся **как код** в каталоге [`observability/`](observability/) и провижнятся сверху вниз при старте контейнеров:

```text
observability/
├── otel-collector/config.yml          # приём OTLP → Prometheus exporter + экспорт логов в Loki
├── prometheus/prometheus.yml          # scrape-таргет otel-collector:8889
├── loki/loki-config.yml               # хранилище Loki
└── grafana/
    ├── provisioning/datasources/datasources.yml   # датасорсы Prometheus + Loki
    ├── provisioning/dashboards/dashboards.yml     # провайдер дашбордов (/etc/grafana/dashboards)
    └── dashboards/beok-api.json                   # сам дашборд «BeOK API»
```

- **Править дашборд** — редактируйте `observability/grafana/dashboards/beok-api.json` в репозитории, затем перезапустите Grafana: `docker compose restart grafana` (или `docker compose up -d`). Изменение версионируется в git.
- **Править датасорсы / конфиги** — редактируйте соответствующий файл в `observability/` и перезапускайте сервис (`docker compose restart grafana|prometheus|loki|otel-collector`).
- **Не импортируйте/экспортируйте JSON вручную через UI:** правки, сделанные в UI, живут в volume `beok-grafana-data` и перезаписываются провижном при рестарте; источник истины — файлы репозитория.
- **`docker compose down -v`** удаляет volume'ы (история метрик/логов и данные приложения), но **не** эти файлы — после следующего `docker compose up` датасорсы и дашборд восстанавливаются автоматически.

> **Граница:** Loki здесь — **локальный** инструмент; целевым production-лог-бэкендом остаётся **Graylog**. Подробности и условия пересмотра — в ADR [`docs/adr/0001-local-observability-stack.md`](docs/adr/0001-local-observability-stack.md).

### Запуск напрямую через Node.js

Сначала соберите фронтенд (Vue 3 → `dist/`), затем запустите сервер (команды из `src/energy/frontend/`):

```powershell
cd src/energy/frontend
npm ci
npm run build
node server.mjs
```

Откройте <http://127.0.0.1:4173>. Для работы журнала отдельно запустите API и PostgreSQL либо задайте `API_URL` на доступный API; по умолчанию прокси использует `http://127.0.0.1:5080`. Параметры `HOST`, `PORT` и `API_URL` можно переопределить переменными окружения. `server.mjs` раздаёт собранный `dist/` (с SPA-fallback на `index.html`) и проксирует `/api`.

Настройки OIDC встраиваются в SPA на этапе сборки (Vite отдаёт только переменные с префиксом `VITE_`). Значения по умолчанию: `VITE_AUTH_ENABLED=true`, `VITE_KEYCLOAK_URL=http://localhost:8080`, `VITE_KEYCLOAK_REALM=beok`, `VITE_KEYCLOAK_CLIENT_ID=beok-frontend`. Чтобы собрать frontend без Keycloak, задайте `$env:VITE_AUTH_ENABLED="false"` (или build-arg `VITE_AUTH_ENABLED=false` в Docker) перед `npm run build`.

### Разработка frontend (Vite dev)

Фронтенд — Vue 3 + Vite (SFC, TypeScript, Pinia), лежит в `src/energy/frontend/`:

```powershell
cd src/energy/frontend
npm ci
npm run dev      # Vite dev-сервер с proxy /api на API
npm run typecheck
npm run build    # сборка в dist/
npm run preview
```

Vite dev-сервер проксирует `/api` на `API_URL` (по умолчанию `http://127.0.0.1:5080`).

Для запуска API напрямую:

```powershell
dotnet run --project src/energy/api
```

API в профиле `Development` читает локальную строку подключения из `src/energy/api/appsettings.Development.json`. Для другого подключения используйте переменную `ConnectionStrings__BeOk`; значения из переменных окружения имеют приоритет над `appsettings.*.json`. В Compose параметры PostgreSQL можно переопределить через `BEOK_DB_NAME`, `BEOK_DB_USER` и `BEOK_DB_PASSWORD`. Без Docker `Authentication:Enabled=false`, поэтому API работает с фиксированным dev-пользователем; для реальной проверки токенов задайте `Authentication__Enabled=true` и параметры Keycloak (`Authentication__Authority`, `Authentication__Audience`).

Локальные тесты:

```powershell
dotnet test BeOk.slnx
```

Интеграционные тесты API запускают PostgreSQL через Testcontainers, поэтому нужен доступный Docker Engine. Для проверки Pinia и API-клиента запустите `npm test` из `src/energy/frontend` после `npm ci`. Тесты используют Node.js 22, Vite и подменяют сетевые вызовы.

Браузерные тесты находятся в `tests/energy/frontend/e2e`. [Установка и запуск Playwright](docs/browser-tests.md) охватывают демо, Keycloak и сравнение снимков «Недели».

### CI и обновления зависимостей (GitHub Actions)

На каждый push в `master` и каждый pull request запускается workflow [`ci.yml`](.github/workflows/ci.yml) с отдельными джобами:

- **frontend** — `npm ci`, `npm test`, `npm run typecheck`, `npm run build`;
- **browser** — сценарии Playwright на демо и с Keycloak, проверки axe на двух ширинах.
- **visual** — сравнение эталонных снимков «Недели» в Windows.
- **backend** — `dotnet build BeOk.slnx`;
- **tests** — `dotnet test BeOk.slnx` (unit + интеграционные API на Testcontainers; Docker есть на `ubuntu-latest`);
- **validate** — `docker compose config --quiet` и `dotnet format BeOk.slnx --verify-no-changes`.

Конфигурация [`dependabot.yml`](.github/dependabot.yml) еженедельно проверяет обновления для `nuget`, `npm`, `github-actions` и `docker`-образов и открывает PR, которые прогоняются этим же CI.

> **Как узнать про сбой обновления:** Dependabot не создаёт PR, если обновление недоступно (конфликт зависимостей, нет совместимой версии). Такие случаи видны в **GitHub → Insights → Dependency graph → Dependabot**, а уведомления приходят на email (Settings → Notifications → Dependabot).

### Стиль и line endings

Правила стиля — в [`.editorconfig`](.editorconfig) (LF, 4 пробела для C#, `camelCase`/`PascalCase`/`_camelCase`). [`.gitattributes`](.gitattributes) с `* text=auto eol=lf` держит LF и в коммитах, и в рабочей копии на всех ОС (включая Windows), поэтому `dotnet format --verify-no-changes` проходит локально так же, как в CI. Перед коммитом локально:

```powershell
dotnet format BeOk.slnx --verify-no-changes
```

### Структура ASP.NET Core API

API сервиса `energy` лежит в `src/energy/api/` и оформлен как обычный ASP.NET Core Web API с контроллерами:

```text
src/energy/api/
├── Controllers/       HTTP routes and status codes
├── Contracts/         request/response DTOs
├── Services/          application operations
├── Domain/            domain model and validation
├── Data/              EF Core context and migrations
├── Configuration/     typed configuration options
├── Extensions/        dependency registration and app startup
├── Program.cs         composition root
└── appsettings.*.json environment configuration
```

`Program.cs` собирает приложение, а обработчики HTTP находятся в `Controllers`. Строка подключения и CORS origins читаются стандартным конфигурационным pipeline ASP.NET Core. Правила `.editorconfig` закрепляют `camelCase` для параметров и локальных переменных, `PascalCase` для публичных членов и `_camelCase` для приватных полей.

В доменной модели вид события задан enum `EnergyEventKind`. В PostgreSQL он хранится как `smallint` (`1` — `Drainer`, `2` — `Restorer`), а HTTP API по-прежнему использует строки `drainer` и `restorer`. Для существующей базы предусмотрена EF Core migration, преобразующая значения.

Frontend не выполняет доменных расчётов. API отдаёт готовые данные через следующие endpoints (все требуют действующий токен с ролью `user`, данные принадлежат владельцу):

- `GET/POST/DELETE /api/energy-events` — журнал событий;
- `GET /api/energy-insights` — недельная сводка, паттерны, quick wins и приоритезированные действия;
- `GET/POST /api/recovery-plan` — активный план восстановления;
- `GET/POST /api/recovery-checkins` — ежедневный check-in и его история. POST требует `planId` из открытой формы. Если план сменился, API вернёт 409. Для новых отметок и событий SPA передаёт `timeZoneId` (IANA), для GET /api/energy-insights — параметр `zone`. Без него аналитика использует UTC;
- `GET /health`, `GET /health/ready` — healthcheck (анонимно).

План восстановления (`RecoveryPlan`) и check-in (`RecoveryCheckIn`) хранятся в PostgreSQL; дневная адаптация плана вычисляется на сервере и не увеличивает нагрузку. Данные прежнего `localStorage` не импортируются.

Тестовые зависимости управляются NuGet в `tests/energy/api/BeOk.Energy.Api.Tests.csproj`. Unit-тесты сервисов используют EF Core InMemory, доменные расчёты покрыты отдельными unit-тестами, а тестовые проверки написаны на `FluentAssertions`; API integration tests запускают настоящий PostgreSQL через Testcontainers.

### Структура репозитория

Сервисы организованы как `src/<service>/{frontend,api}`, тесты — `tests/<service>/{frontend,api}`:

```text
src/
└── energy/
    ├── frontend/    Vue 3 SPA (Vite, TypeScript, Pinia) + package.json, server.mjs, Dockerfile
    └── api/         ASP.NET Core API: BeOk.Energy.Api.csproj, Domain, Data, Controllers, ...
tests/
└── energy/
    ├── frontend/    тесты Pinia и API-клиента
    └── api/         BeOk.Energy.Api.Tests.csproj (xUnit + Testcontainers)
```

Новый сервис добавляется по тому же правилу: `src/<service>/{frontend,api}` и `tests/<service>/{frontend,api}`.

## Архитектурный маршрут

Для быстрого знакомства:

1. [Архитектурный кейс](docs/architecture-overview.md) — требования, SDD/OpenSpec, технологии, решения и ограничения.
2. [Архитектура MVP](docs/architecture-mvp.md) — текущее локальное приложение и его границы.
3. [Целевая архитектура](docs/architecture-target.md) — C4, deployment, масштабирование, ClickHouse и архивирование.
4. [Обоснование технологий](docs/architecture.md) — почему выбраны представители стека, альтернативы и условия пересмотра.
5. [System design baseline](docs/system-design.md) — аудитория, профиль нагрузки, SLO, RTO/RPO, безопасность и хранение.
6. [Индекс схем](docs/architecture-diagrams.md) — список архитектурных представлений и объяснение уровней C4.

## Требования и разработка

Проект использует OpenSpec в рамках spec-driven development. Требования и изменения находятся в [`openspec/`](openspec/); системные ограничения и архитектура — в [`docs/`](docs/). Это разделяет **что и зачем строим** от **как система может быть устроена**.

## Что демонстрирует проект

- моделирование требований и границ MVP;
- разделение текущего состояния и долгосрочного архитектурного видения;
- C4 Context, Container и Component, а также deployment/data-flow/sequence diagrams;
- объяснение архитектурных решений, альтернатив, рисков и триггеров пересмотра;
- проектирование горизонтального масштабирования, отказоустойчивости, приватности, аналитики и архивации;
- честное обозначение расчётных допущений и нефункциональных требований, которые ещё нужно проверить.

[Самооценка — опрос, карта факторов и история](docs/assessment.md)

### Оценка идей на неделю

В разделе «Неделя» откройте «Оценить идею» под основным советом или в списке других идей. Если попробовали, выберите «Помогло», «Без изменений» или «Стало хуже». Откройте отметку повторно, чтобы изменить или убрать её. Пропуск ничего не сохраняет.

После миграции AddActionFeedback PostgreSQL хранит последнюю отметку владельца по виду действия и типу события. Она остаётся при смене недели и позиции идеи. Пока идея отсутствует в обзоре, её отметка не показывается. Оценка не меняет план и порядок советов.

### История восстановления

В разделе «План» под кнопками показаны пять последних отметок активного плана. «Показать ещё» раскрывает следующие пять. У каждой отметки свои дата и время в часовом поясе устройства, энергия, стресс, прогресс, признак перегруза и расчётная нагрузка. В демо выберите профиль «Восстановление», чтобы увидеть 14 отметок.

GET /api/recovery-checkins и поле checkIn в ответе POST возвращают loadScore. Нагрузка фиксируется при сохранении отметки. Перегруз, срыв из-за перегруза, энергия до 2 или стресс от 4 предлагают выбрать шаги на сегодня. Изначально остаётся весь список. Выполнение можно отмечать отдельно, а выбранные ограничения и галочки действуют до местной полуночи.

Миграция PlanLifecycle добавляет историю правок и выполнения. GET /api/recovery-plan/history возвращает прежние планы владельца. Для активного плана доступны POST /api/recovery-plan/{id}/edit, /day и /finish. Срок включает день создания в зоне устройства, сохранённой при создании. Для старых планов без зоны применяется UTC. По истечении срока API сразу исключает план из активных при чтении, отдельный фоновый процесс не нужен. Из истории можно начать новый план по образцу старого.

### Работа с журналом

Поиск по названию и контексту сочетается с фильтром влияния. В «Неделе» выберите день на графике и нажмите «Записи за этот день». График и журнал используют часовой пояс устройства. «Все даты» снимает ограничение по дню, сохраняя остальные условия.

«Повторить» открывает форму с данными прежнего события. Перед сохранением их можно изменить. Новая запись получает текущее время и может оказаться вне выбранных фильтров.

[План функций и следующая очередь](docs/feature-plan.md)
