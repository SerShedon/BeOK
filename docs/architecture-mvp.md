# BeOK — архитектура MVP на локальной машине

> **Назначение:** показать текущий локальный прототип, ближайший прикладной MVP и границы этапов. Это не production-топология.

Связанные документы: [`architecture-overview.md`](architecture-overview.md), [`architecture.md`](architecture.md), [`system-design.md`](system-design.md).

## 1. Текущее состояние и цель MVP

### Реализовано в текущем прототипе

- открыть приложение (вход через Keycloak);
- записать события потери и восстановления энергии;
- открыть историю, недельные паттерны и quick wins;
- задать цель и план восстановления;
- выполнить ежедневный check-in и адаптировать план.

Текущая реализация и локальный запуск доступны в корне репозитория. Журнал событий, недельная аналитика, план восстановления и check-in обслуживаются ASP.NET Core API и PostgreSQL, а frontend работает как тонкий клиент и не хранит доменные данные в браузере. Вход выполняется через **Keycloak** (OIDC); пользователи хранятся в таблице `users` API, доменные записи разделены по владельцу (`OwnerId`), роль `user` проверяется на сервере. Multi-tenant за пределами одного realm и несколько ролей пока не реализованы.

### Запланировано продуктовыми спецификациями

- контекстное понимание факторов выгорания;
- самооценка симптомов и история результатов;
- red flags, рекомендации срочности и безопасные инструкции.

Эти capability описаны в OpenSpec, но не следует считать их реализованными в текущем прототипе.

### Цель прикладного MVP

Проверить перечисленные продуктовые сценарии, подготовить модель данных/API и проверить границы доменов до усложнения инфраструктуры.

MVP не доказывает целевые 5 млн DAU, 99.99% доступности, multi-zone failover или production RPO/RTO. Его задача — проверить продуктовую ценность и текущие сценарии, а затем подготовить модель данных, API-контракты и границы доменов для прикладного backend перед усложнением инфраструктуры.

## 2. Состав MVP

Текущий локальный MVP — Vue 3 SPA на Vite (SFC, TypeScript, Pinia), собираемая в `dist/`, Node.js-сервер [`server.mjs`](../src/energy/frontend/server.mjs) со статикой (`dist/`) и same-origin proxy `/api`, ASP.NET Core API, PostgreSQL и Keycloak (OIDC). Журнал событий, недельная аналитика, план восстановления и check-in хранятся и рассчитываются на сервере. Все доменные области backend остаются модулями одного процесса. Исходники разнесены по сервисам: frontend — `src/energy/frontend/`, backend — `src/energy/api/`, тесты — `tests/energy/api/` и `tests/energy/frontend/`.

```mermaid
flowchart TB
    browser["Браузер разработчика / тестировщика"]

    subgraph machine["Одна локальная машина"]
        service["Node.js web server\nserver.mjs\nstatic files + /api proxy"]
        api["Прикладной MVP\nASP.NET Core API\nодин модульный сервис"]
        pg[("PostgreSQL local\nжурнал, аналитика, план, check-in\nusers")]
        kc["Keycloak\nrealm beok (OIDC)"]
        obs["Стек наблюдаемости\nOTel Collector + Prometheus\n+ Grafana + Loki (локально)"]
        compose["Docker Compose\nfrontend + API + PostgreSQL\n+ Keycloak + observability"]
    end

    browser -->|"http://localhost:4173\nстатические файлы"| service
    browser -->|"same-origin /api через proxy"| service
    browser -->|"OIDC login (PKCE)"| kc
    service --> api
    api --> pg
    api -->|"JWKS / OIDC metadata"| kc
    api -.->|"OTLP метрики и логи"| obs
    compose -.-> service
    compose -.-> pg
    compose -.-> kc
    compose -.-> obs
```

## 3. C4 Container для прикладного MVP

В текущем прикладном MVP контейнерный уровень остаётся небольшим: Vue 3 UI, Node.js web/proxy, один backend-сервис, PostgreSQL и Keycloak (OIDC). Отдельные микросервисы, Redis, Kafka, Kubernetes и Graylog не добавляются. Рядом локально поднимается стек наблюдаемости (OTel Collector, Prometheus, Grafana, Loki) — как инструмент проверки, не как часть production-контура.

```mermaid
flowchart LR
    user["Пользователь"] --> browser["Браузер\nVue 3 UI"]
    browser --> static["Node.js web server\nstatic files + same-origin proxy"]
    browser --> api["BeOK API\nASP.NET Core\nприкладной MVP"]
    browser -->|"OIDC login"| kc["Keycloak\nrealm beok"]
    api -->|"JWT validation (JWKS)"| kc
    api --> storage[("PostgreSQL")]
    api -.-> logs["stdout / stderr"]
```

Журнал событий, аналитика, план восстановления и check-in хранятся и рассчитываются на сервере (ASP.NET Core + PostgreSQL). Контракты API и схема данных сохраняют доменные границы, чтобы последующее выделение сервисов не требовало переписывать продуктовые сценарии.

Аутентификация и владение данными:

- вход — OIDC через Keycloak (SPA public client + PKCE, `keycloak-js`), SPA передаёт `Authorization: Bearer <access token>`;
- API валидирует JWT (подпись, issuer, audience `beok-api`, срок) и требует роль `user` (realm-роль из `realm_access`); `/health*` анонимны;
- `UserProvisioningMiddleware` синхронизирует пользователя из токена (`sub` → таблица `users`, `Username` из `preferred_username`) и кладёт внутренний ID в `ICurrentUserAccessor`;
- доменные записи имеют `OwnerId` (FK → `users.Id`), все запросы фильтруются по владельцу;
- все первичные ключи — **UUIDv7** (`Guid.CreateVersion7()`).

Аутентификация отключается флагом `Authentication:Enabled`: вне Docker (`false`) используется фиксированный dev-пользователь, в окружении `Testing` — тестовая схема; в Docker — реальный JWT Bearer. Подробности и условия пересмотра — в ADR [`docs/adr/0002-authentication-keycloak.md`](adr/0002-authentication-keycloak.md).

### Структура backend-проекта

ASP.NET Core API сервиса `energy` (в `src/energy/api/`) использует обычную структуру Web API с контроллерами и разделением ответственности:

```text
src/energy/api/
├── Controllers/       HTTP-маршруты и статусы ответов
├── Contracts/         DTO запросов и ответов
├── Services/          прикладные операции журнала
├── Domain/            сущность и доменная валидация
├── Data/              EF Core context и migrations
├── Configuration/     типизированные настройки
├── Extensions/        регистрация зависимостей и запуск приложения
└── Program.cs         composition root
```

`appsettings.json` содержит общие настройки и разрешённые frontend origins, `appsettings.Development.json` — локальное подключение к PostgreSQL. В Docker connection string передаётся через `ConnectionStrings__BeOk` из Compose, поэтому его можно переопределить переменными окружения без изменения исходников. Секция `Authentication` задаёт флаг включения, `Authority`/`MetadataAddress`/`Audience` Keycloak и требуемую роль.

Вид события внутри backend — enum `EnergyEventKind`; в PostgreSQL он отображается в `smallint` (`1`/`2`) с check constraint. HTTP-контракт сохраняет строки `drainer`/`restorer`, чтобы frontend не зависел от физического типа колонки.

## 4. Доменные компоненты внутри одного сервиса

```mermaid
flowchart TB
    http["HTTP / application API"]
    journal["Energy Journal\nсобытия энергии"]
    assessment["Self-assessment\nсамооценка и история"]
    safety["Health Signals & Safety\nred flags и инструкции"]
    recovery["Recovery Plan\nцели, check-in, план"]
    insights["Insights\nбазовая статистика"]
    content["Content\nобразовательные материалы"]
    policy["Application services\nвалидация, auth, политики"]
    storage["Persistence layer"]
    db[("PostgreSQL\nжурнал, аналитика, план, check-in")]

    http --> journal
    http --> assessment
    http --> safety
    http --> recovery
    http --> insights
    http --> content
    journal --> policy
    assessment --> policy
    safety --> policy
    recovery --> policy
    insights --> policy
    content --> policy
    policy --> storage
    storage --> db
```

Компоненты остаются модулями одного сервиса. Это позволяет начать с простого запуска, но не превращать backend в неструктурированный код. `Energy Journal` владеет событиями энергии; `Self-assessment` и `Health Signals & Safety` владеют чувствительными результатами; `Insights` отделяет простую статистику от будущих тяжёлых расчётов.

## 5. Критичный пользовательский поток

```mermaid
sequenceDiagram
    actor U as Пользователь
    participant B as Браузер
    participant S as BeOK UI / API
    participant D as PostgreSQL: журнал, аналитика, план, check-in

    U->>B: Открывает приложение
    B->>S: HTTP-запрос страницы и same-origin API proxy
    S->>D: Читает сохранённое состояние
    D-->>S: Данные
    S-->>B: Экран и данные
    U->>B: Добавляет событие энергии
    B->>S: API запрос журнала / аналитики / плана / check-in
    S->>D: Сохраняет изменение
    D-->>S: Успешное сохранение
    S-->>B: Подтверждение
    B-->>U: Показывает «сохранено»
```

Интерфейс не сообщает «сохранено», пока хранилище не подтвердило запись. Локальный черновик допускается только с явным статусом, коротким сроком жизни и защитой чувствительных данных.

## 6. Локальная наблюдаемость

- Формат логов — структурированный, без текста дневника, ответов самооценки, токенов и других чувствительных данных.
- В локальном Docker Compose поднят стек наблюдаемости: **OpenTelemetry** в API (метрики ASP.NET Core/HttpClient/runtime + логи по OTLP), **OTel Collector**, **Prometheus**, **Grafana** и **Loki**. UI доступен только на loopback:
  - Grafana — `http://127.0.0.1:3001` (датасорсы Prometheus + Loki, дашборд «BeOK API»);
  - Prometheus — `http://127.0.0.1:9090`.
- Инструментация включается флагом `Observability:Enabled` (по умолчанию вне Docker выключена), поэтому `dotnet run` и тесты не требуют стека наблюдаемости.
- Экспорт телеметрии асинхронный: недоступность Collector/Prometheus/Loki не влияет на пользовательские запросы API.
- **Loki — локальный инструмент**, целевым production-лог-бэкендом остаётся **Graylog**. Prometheus/Grafana также остаются локальной проверкой подхода, а не production-инсталляцией.
- Graylog, Kafka, ClickHouse и Kubernetes в MVP отсутствуют.

## 7. Переход от MVP к production

1. Зафиксировать доменные сущности и API-контракты.
2. Перевести журнал серверного состояния на PostgreSQL — выполнено для первого вертикального среза.
3. Перевести следующие capability на модульный ASP.NET Core backend по мере стабилизации контрактов.
4. Добавить backup/PITR, базовое мониторирование и проверку восстановления.
5. По измерениям определить, какие домены требуют отдельного сервиса, кэша, очереди или независимого масштабирования.

Один локальный сервис — осознанная граница MVP. Он уменьшает время проверки продукта и одновременно оставляет доменные границы, которые можно раскрыть в целевой архитектуре.
