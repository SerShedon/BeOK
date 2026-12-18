# BeOK — целевая архитектура масштабируемого продукта

> **Назначение:** показать обозримое production-видение BeOK для роста продукта, нескольких команд и высокой нагрузки. Это архитектурное направление, которое вводится поэтапно после измерений.

Связанные документы: [`architecture-overview.md`](architecture-overview.md), [`architecture.md`](architecture.md), [`system-design.md`](system-design.md).

## 1. Целевое устройство

Целевая архитектура развивается из модульного монолита в несколько доменных сервисов. На первом прикладном шаге это один ASP.NET Core API и PostgreSQL; самостоятельные сервисы появляются только при наличии измеримой причины. Выделение сервиса происходит, если оно даёт хотя бы одно из преимуществ:

- независимое горизонтальное масштабирование;
- отдельный цикл релизов;
- изоляция отказов;
- отдельное владение данными и ответственность команды;
- независимая обработка тяжёлого или асинхронного workload.

Целевой стек включает Kubernetes, ASP.NET Core, PostgreSQL, Redis, Kafka, OpenTelemetry, Prometheus/Grafana, Graylog, ClickHouse и object storage для backup/архива. Компоненты не вводятся одновременно без подтверждённой потребности.

## 2. C4 Context — уровень 1

```mermaid
flowchart LR
    user["Пользователь BeOK\nweb / мобильный браузер"]
    ops["Оператор / поддержка\nминимальный привилегированный доступ"]
    beok["BeOK\nжурнал энергии, самооценка,\nпланы, статистика и safe content"]
    delivery["Провайдер email / push\nопциональная интеграция"]
    monitoring["Внутренняя наблюдаемость\nметрики, логи, traces, alerts"]

    user -->|"HTTPS: собственные данные"| beok
    ops -->|"аудитируемые операции"| beok
    beok -.->|"техническая телеметрия"| monitoring
    beok -.->|"минимальные данные уведомлений"| delivery
```

Браузер и внешние интеграции недоверенные. Сервер проверяет аутентификацию, авторизацию и владение каждой персональной записью. Пользовательские данные по умолчанию непубличны.

## 3. C4 Container — уровень 2

```mermaid
flowchart TB
    browser["Vue 3 SPA\nпозднее Angular только при отдельном ADR"]
    edge["CDN / WAF / TLS edge"]
    gateway["API Gateway / ingress\nrate limits, routing, auth policy"]
    identity["Identity service\nаккаунты, сессии, доступ"]
    journal["Energy Journal service\nASP.NET Core"]
    safety["Assessment & Safety service\nсамооценка и red flags"]
    recovery["Recovery Planning service\nцели и check-in"]
    insights["Insights service\nагрегаты и weekly insights"]
    content["Content service / CMS"]
    workers["Background workers\nнезависимое масштабирование"]
    kafka["Kafka\nсобытия и replay"]
    postgres[("PostgreSQL HA\nтранзакционный источник истины")]
    redis[("Redis HA\nкэш и rate-limit state")]
    clickhouse[("ClickHouse\nOLAP и агрегированные отчёты")]
    otel["OpenTelemetry Collector"]
    prometheus[("Prometheus\nметрики")]
    graylog["Graylog\nцентрализованные логи"]
    grafana["Grafana\nдашборды и alerts"]
    backup[("Backup object storage\nPITR / WAL")]

    browser --> edge --> gateway
    gateway --> identity
    gateway --> journal
    gateway --> safety
    gateway --> recovery
    gateway --> insights
    gateway --> content
    identity --> postgres
    journal --> postgres
    safety --> postgres
    recovery --> postgres
    insights --> postgres
    content --> postgres
    journal -.->|"transactional outbox"| kafka
    safety -.-> kafka
    recovery -.-> kafka
    kafka --> workers
    workers --> insights
    workers --> postgres
    kafka --> clickhouse
    journal -.-> redis
    insights -.-> redis
    postgres -->|"encrypted backup / WAL"| backup
    gateway -.-> otel
    journal -.-> otel
    safety -.-> otel
    insights -.-> otel
    workers -.-> otel
    otel --> prometheus
    otel --> graylog
    prometheus --> grafana
    graylog --> grafana
```

### Основные правила

- PostgreSQL — источник истины для транзакционных пользовательских данных.
- Redis не хранит единственную копию важных данных; cache miss не должен ломать корректность.
- Kafka вводится для долговечных событий, replay, независимых consumers и backpressure isolation. Для раннего production достаточно PostgreSQL outbox + worker, если измерения не требуют Kafka.
- ClickHouse обслуживает OLAP и агрегированные отчёты, но не запись пользовательского журнала.
- API отвечает об успешном сохранении только после commit в PostgreSQL.
- Логи и метрики не содержат дневниковый текст, ответы самооценки, токены и прямые идентификаторы пользователя.
- В локальном MVP уже реализован ограниченный вариант этого контура: OTel Collector + Prometheus + Grafana + Loki (Loki — только локально, в target — Graylog). OTel Collector здесь — та же точка сборки, что и в целевой схеме, поэтому смена лог-бэкенда на Graylog не меняет модель инструментации API.

## 4. C4 Component — уровень 3

```mermaid
flowchart TB
    http["HTTP API contract"]
    auth["Identity & Access\nсессии, роли, ownership"]
    journal["Energy Journal\nсобытия и история"]
    assessment["Self-assessment\nрезультаты и история"]
    safety["Health Signals & Safety\nred flags и детерминированные инструкции"]
    recovery["Recovery Plan\nцели, check-in, адаптация"]
    insights["Insights\nбазовая статистика / weekly jobs"]
    content["Content\nобразовательные материалы"]
    policies["Application services\nвалидация, транзакции, privacy policies"]
    outbox["Transactional outbox"]
    persistence["Persistence adapters"]
    db[("PostgreSQL")]
    cache[("Redis")]

    http --> auth
    http --> journal
    http --> assessment
    http --> safety
    http --> recovery
    http --> insights
    http --> content
    auth --> policies
    journal --> policies
    assessment --> policies
    safety --> policies
    recovery --> policies
    insights --> policies
    content --> policies
    policies --> persistence
    policies --> outbox
    persistence --> db
    persistence -.-> cache
```

Доменные модули сначала работают внутри одного .NET-приложения. При выделении сервисов каждый сервис получает ясный API-контракт и владельца данных; произвольное чтение чужих таблиц не допускается.

## 5. Deployment и масштабирование

```mermaid
flowchart TB
    users["Пользователи в России"] --> edge["CDN / WAF / TLS"]
    edge --> lb["Regional load balancer / ingress"]

    subgraph region["Российский production-регион"]
        subgraph az1["Зона A"]
            nodes1["Kubernetes worker nodes"]
            pods1["Identity / Journal / Safety pods"]
            worker1["Insights workers"]
            primary["PostgreSQL primary"]
        end
        subgraph az2["Зона B"]
            nodes2["Kubernetes worker nodes"]
            pods2["API/service replicas"]
            worker2["Worker replicas"]
            replica["PostgreSQL standby / replica"]
        end
        subgraph az3["Зона C, если доступна"]
            nodes3["Kubernetes worker nodes"]
            pods3["API/service replicas"]
            collector["Telemetry collector"]
        end
        redis["Redis HA"]
        kafka["Kafka cluster"]
        graylog["Graylog nodes"]
    end

    backup[("Encrypted backup object storage\nPITR / WAL")]
    userArchive[("User-data archive storage\nselected records older than 1 year")]
    logArchive[("Graylog archive storage\nseparate retention policy")]
    dashboards["Internal dashboards / alerts"]

    lb --> nodes1
    lb --> nodes2
    lb --> nodes3
    nodes1 --> pods1
    nodes1 --> worker1
    nodes2 --> pods2
    nodes2 --> worker2
    nodes3 --> pods3
    pods1 --> primary
    pods2 --> primary
    pods3 --> primary
    primary -.->|"replication / failover"| replica
    pods1 -.-> redis
    pods2 -.-> redis
    pods3 -.-> redis
    worker1 --> kafka
    worker2 --> kafka
    primary --> backup
    graylog -->|"hot retention -> log archive / delete"| logArchive
    collector --> dashboards
```

### Как организовано масштабирование

| Уровень | Механизм | Контроль |
| --- | --- | --- |
| Static frontend | CDN/edge cache | персональные ответы не кешируются публично |
| API | stateless pods, HPA по CPU/RPS/latency | readiness, graceful shutdown, rate limits, resource limits |
| Workers | отдельные deployments и consumer groups | Kafka lag, retry/DLQ, идемпотентность, лимиты нагрузки на БД |
| PostgreSQL | vertical scaling, read replicas, индексы, партиционирование; позднее доменное разделение/sharding | write capacity, replication lag, backup, consistency |
| Redis | HA и sharding при необходимости | TTL, eviction, cache stampede protection |
| Kafka | partitions и consumer groups | partition key, порядок только внутри partition, backpressure |
| Graylog | inputs/processors и хранение по hot/archive retention | объём ingest и запрет чувствительных payload |
| ClickHouse | shards/replicas и отдельные аналитические consumers | минимизация данных, TTL, стоимость запросов |

## 6. ClickHouse и аналитическая отчётность

```mermaid
flowchart LR
    services["Доменные сервисы"] -->|"транзакция + outbox"| pg[("PostgreSQL\nисточник истины")]
    pg -->|"отобранные события / CDC"| kafka["Kafka\nцелевая потоковая шина"]
    kafka --> consumer["Analytics consumer\nминимизация и агрегация"]
    consumer --> ch[("ClickHouse\nOLAP")]
    user["Персональный интерфейс"] --> api["BeOK API"]
    api --> pg
    analyst["Ограниченная аналитическая роль"] --> bi["BI / продуктовые дашборды"]
    bi --> ch
```

MVP и первый production используют PostgreSQL для простых персональных отчётов. ClickHouse вводится, когда тяжёлые группировки по событиям начинают конкурировать с транзакционным workload или превышают допустимые latency/cost. В ClickHouse передаются минимальные события и агрегаты; дневниковый текст и ответы самооценки туда не копируются «на всякий случай».

## 7. Архивирование данных старше года

Выбранные долгоживущие пользовательские данные после одного года переводятся из online PostgreSQL в более дешёвый архивный слой. Это не backup и не автоматическое правило для всех категорий: более короткие сроки хранения, пользовательское удаление/экспорт и законодательство имеют приоритет.

```mermaid
flowchart LR
    app["Доменные сервисы"] --> pg[("Online PostgreSQL")]
    pg -->|"retention job\nwatermark + checksum"| job["Archive job\nmanifest + encryption"]
    job --> obj[("Archive object storage")]
    job --> catalog[("Archive catalog\nтип, даты, schema version, checksum")]
    app -->|"архивный запрос"| restore["Restore/read service\nownership + audit"]
    restore --> catalog
    restore --> obj
    deletion["Удаление / retention expiry"] --> pg
    deletion --> obj
    deletion --> catalog
```

Перенос идемпотентный: сначала export, checksum и manifest, затем очистка online-копии. Архив шифруется, доступен только сервису восстановления и ограниченным ролям, а запросы удаления/экспорта распространяются на online-слой, кэш, индексы и архив. Backup хранится отдельно и имеет собственный срок жизни.

## 8. Отказные режимы

| Отказ | Поведение |
| --- | --- |
| Redis | Работа через PostgreSQL; увеличиваются latency и нагрузка на БД |
| Worker/Kafka | Запись остаётся сохранённой; insights задерживаются, outbox ждёт обработки |
| ClickHouse | Транзакционный продукт продолжает работу; продуктовые отчёты могут быть неактуальны |
| PostgreSQL primary | Новая запись не подтверждается до failover; read-only возможен только при надёжном чтении |
| Один pod/узел/зона | Kubernetes и балансировщик направляют трафик на оставшиеся реплики |
| Весь регион | Требуется отдельный DR-регион и процедура; active-active не входит в первый production-контур |

## 9. Целевые архитектурные решения

1. Начать с модульного монолита, затем выделять сервисы по нагрузке, релизам и изоляции отказов.
2. PostgreSQL остаётся источником истины; ClickHouse предназначен для OLAP.
3. Kafka используется при необходимости replay и независимых consumers; до этого достаточно outbox/worker.
4. Kubernetes вводится вместе с CI/CD, наблюдаемостью, управлением секретами, ресурсными лимитами и ответственными за эксплуатацию.
5. Пользовательские данные приватны по умолчанию; наблюдаемость и аналитика получают минимально необходимые данные.
6. Production начинается в российской географии; международные регионы и DR проектируются отдельным этапом.
