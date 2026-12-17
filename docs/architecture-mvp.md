# BeOK — архитектура MVP на локальной машине

> **Назначение:** показать текущий локальный прототип, ближайший прикладной MVP и границы этапов. Это не production-топология.

Связанные документы: [`architecture-overview.md`](architecture-overview.md), [`architecture.md`](architecture.md), [`system-design.md`](system-design.md).

## 1. Текущее состояние и цель MVP

### Реализовано в текущем прототипе

- открыть приложение;
- записать события потери и восстановления энергии;
- открыть историю, недельные паттерны и quick wins;
- задать цель и план восстановления;
- выполнить ежедневный check-in и адаптировать план.

Текущая реализация и локальный запуск доступны в корне репозитория. Серверная авторизация и multi-user модель отсутствуют; журнал событий уже обслуживается ASP.NET Core API и PostgreSQL, а план восстановления и check-in пока используют `localStorage`.

### Запланировано продуктовыми спецификациями

- контекстное понимание факторов выгорания;
- самооценка симптомов и история результатов;
- red flags, рекомендации срочности и безопасные инструкции.

Эти capability описаны в OpenSpec, но не следует считать их реализованными в текущем прототипе.

### Цель прикладного MVP

Проверить перечисленные продуктовые сценарии, подготовить модель данных/API и проверить границы доменов до усложнения инфраструктуры.

MVP не доказывает целевые 5 млн DAU, 99.99% доступности, multi-zone failover или production RPO/RTO. Его задача — проверить продуктовую ценность и текущие сценарии, а затем подготовить модель данных, API-контракты и границы доменов для прикладного backend перед усложнением инфраструктуры.

## 2. Состав MVP

Текущий локальный MVP — статический frontend на HTML/CSS и vanilla JavaScript с ES modules, Node.js-сервер [`server.mjs`](../server.mjs) со статикой и same-origin proxy `/api`, ASP.NET Core API и PostgreSQL. Журнал событий хранится на сервере, а план восстановления и check-in остаются в `localStorage` до отдельной миграции. Все доменные области backend остаются модулями одного процесса.

```mermaid
flowchart TB
    browser["Браузер разработчика / тестировщика"]

    subgraph machine["Одна локальная машина"]
        service["Node.js web server\nserver.mjs\nstatic files + /api proxy"]
        browserStore[("Browser localStorage\nплан + check-ins")]
        api["Прикладной MVP\nASP.NET Core API\nодин модульный сервис"]
        pg[("PostgreSQL local\nжурнал событий")]
        logs["stdout / stderr\nлокальные логи"]
        compose["Docker Compose\nfrontend + API + PostgreSQL"]
    end

    browser -->|"http://localhost:4173\nстатические файлы"| service
    browser -->|"план, check-ins"| browserStore
    browser -->|"same-origin /api через proxy"| service
    service --> api
    api --> pg
    compose -.-> service
    compose -.-> pg
    service --> logs
```

## 3. C4 Container для прикладного MVP

В текущем прикладном MVP контейнерный уровень остаётся небольшим: vanilla JS UI, Node.js web/proxy, один backend-сервис и PostgreSQL. Отдельные микросервисы, Redis, Kafka, Kubernetes и Graylog не добавляются.

```mermaid
flowchart LR
    user["Пользователь"] --> browser["Браузер\nVue UI / vanilla JS сейчас"]
    browser --> static["Node.js web server\nstatic files + same-origin proxy"]
    browser --> api["BeOK API\nASP.NET Core\nприкладной MVP"]
    api --> storage[("PostgreSQL")]
    api -.-> logs["stdout / stderr"]
```

Журнал событий хранится в PostgreSQL через API, тогда как план восстановления и check-in пока остаются в `localStorage`. Контракты API и схема данных сохраняют доменные границы, чтобы последующее выделение сервисов не требовало переписывать продуктовые сценарии.

### Структура backend-проекта

ASP.NET Core API использует обычную структуру Web API с контроллерами и разделением ответственности:

```text
src/BeOk.Api/
├── Controllers/       HTTP-маршруты и статусы ответов
├── Contracts/         DTO запросов и ответов
├── Services/          прикладные операции журнала
├── Domain/            сущность и доменная валидация
├── Data/              EF Core context и migrations
├── Configuration/     типизированные настройки
├── Extensions/        регистрация зависимостей и запуск приложения
└── Program.cs         composition root
```

`appsettings.json` содержит общие настройки и разрешённые frontend origins, `appsettings.Development.json` — локальное подключение к PostgreSQL. В Docker connection string передаётся через `ConnectionStrings__BeOk` из Compose, поэтому его можно переопределить переменными окружения без изменения исходников.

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
    db[("localStorage: план/check-in\nPostgreSQL: журнал событий")]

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
    participant D as localStorage: план/check-in / PostgreSQL: журнал

    U->>B: Открывает приложение
    B->>S: HTTP-запрос страницы и same-origin API proxy
    S->>D: Читает сохранённое состояние
    D-->>S: Данные
    S-->>B: Экран и данные
    U->>B: Добавляет событие энергии
    B->>S: API запрос журнала / localStorage для plan/check-in
    S->>D: Сохраняет изменение
    D-->>S: Успешное сохранение
    S-->>B: Подтверждение
    B-->>U: Показывает «сохранено»
```

Интерфейс не сообщает «сохранено», пока хранилище не подтвердило запись. Локальный черновик допускается только с явным статусом, коротким сроком жизни и защитой чувствительных данных.

## 6. Локальная наблюдаемость

- Логи приложения — stdout/stderr; для контейнеров достаточно `docker compose logs`.
- Формат логов — структурированный, без текста дневника, ответов самооценки, токенов и других чувствительных данных.
- Локальные health-check и базовые метрики добавляются вместе с прикладным backend.
- Prometheus/Grafana и Loki могут использоваться как локальные инструменты обучения и проверки, но не являются обязательной частью MVP.
- Graylog, Kafka, ClickHouse и Kubernetes в MVP отсутствуют.

## 7. Переход от MVP к production

1. Зафиксировать доменные сущности и API-контракты.
2. Перевести журнал серверного состояния на PostgreSQL — выполнено для первого вертикального среза.
3. Перевести следующие capability на модульный ASP.NET Core backend по мере стабилизации контрактов.
4. Добавить backup/PITR, базовое мониторирование и проверку восстановления.
5. По измерениям определить, какие домены требуют отдельного сервиса, кэша, очереди или независимого масштабирования.

Один локальный сервис — осознанная граница MVP. Он уменьшает время проверки продукта и одновременно оставляет доменные границы, которые можно раскрыть в целевой архитектуре.
