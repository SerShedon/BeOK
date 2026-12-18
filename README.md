# BeOK — wellbeing-приложение и архитектурный кейс

BeOK — pet-проект о том, как развивать продукт от локального MVP к обоснованной целевой архитектуре. В репозитории можно посмотреть как работающий прототип, так и требования, OpenSpec/SDD-процесс, C4-представления и технические компромиссы.

> **Важно:** production-архитектура — целевое видение и предмет проектирования. Она не развёрнута и не прошла нагрузочную проверку. Текущий локальный MVP использует Vue 3 SPA как тонкий клиент, ASP.NET Core API и PostgreSQL; журнал событий, недельная аналитика, план восстановления и check-in хранятся и рассчитываются на сервере.

## Быстрый старт

### Docker (рекомендуется)

Нужны Docker Engine и Docker Compose. Из корня проекта:

```powershell
docker compose up --build -d
docker compose ps
```

Откройте <http://127.0.0.1:4173>. Журнал событий, недельная аналитика, план восстановления и check-in хранятся в PostgreSQL. Просмотр логов и остановка:

```powershell
docker compose logs -f
docker compose down
```

Чтобы использовать другой локальный порт frontend, задайте `BEOK_PORT`, например `$env:BEOK_PORT=8080` перед запуском Compose. Серверный журнал сохраняется в именованном volume `beok-postgres-data`.

Для осознанного удаления локального серверного журнала выполните `docker compose down -v`, затем запустите Compose заново. Это удалит volume PostgreSQL; старые записи из browser `localStorage` в новую базу не импортируются.

### Наблюдаемость (Grafana, Prometheus, Loki)

`docker compose up` дополнительно поднимает локальный стек наблюдаемости. Все UI-порты — только на loopback:

- **Grafana** — <http://127.0.0.1:3001> (анонимный доступ, датасорсы Prometheus + Loki, дашборд «BeOK API»: RPS, p95 latency, доля 5xx, панель логов API);
- **Prometheus** — <http://127.0.0.1:9090>;
- **Loki** — <http://127.0.0.1:3100>.

ASP.NET Core API инструментирован через **OpenTelemetry** и экспортирует метрики (ASP.NET Core/HttpClient/runtime) и структурированные логи по OTLP в **OTel Collector**, который отдаёт метрики Prometheus и доставляет логи в Loki. Инструментация включается флагом `Observability:Enabled` (в `appsettings.json` — `false`, в `appsettings.Docker.json` — `true`), поэтому локальный `dotnet run` и тесты не требуют стека наблюдаемости.

Чтобы увидеть данные на дашборде, выполните несколько запросов к API (например, откройте приложение и добавьте событие) — метрики и логи появятся в Grafana через 10–20 секунд.

> **Граница:** Loki здесь — **локальный** инструмент; целевым production-лог-бэкендом остаётся **Graylog**. Подробности и условия пересмотра — в ADR [`docs/adr/0001-local-observability-stack.md`](docs/adr/0001-local-observability-stack.md).

### Запуск напрямую через Node.js

Сначала соберите фронтенд (Vue 3 → `dist/`), затем запустите сервер:

```powershell
npm install
npm run build
node server.mjs
```

Откройте <http://127.0.0.1:4173>. Для работы журнала отдельно запустите API и PostgreSQL либо задайте `API_URL` на доступный API; по умолчанию прокси использует `http://127.0.0.1:5080`. Параметры `HOST`, `PORT` и `API_URL` можно переопределить переменными окружения. `server.mjs` раздаёт собранный `dist/` (с SPA-fallback на `index.html`) и проксирует `/api`.

### Разработка frontend (Vite dev)

Фронтенд — Vue 3 + Vite (SFC, TypeScript, Pinia):

```powershell
npm install
npm run dev      # Vite dev-сервер с proxy /api на API
npm run typecheck
npm run build    # сборка в dist/
npm run preview
```

Vite dev-сервер проксирует `/api` на `API_URL` (по умолчанию `http://127.0.0.1:5080`).

Для запуска API напрямую:

```powershell
dotnet run --project src/BeOk.Api
```

API в профиле `Development` читает локальную строку подключения из `src/BeOk.Api/appsettings.Development.json`. Для другого подключения используйте переменную `ConnectionStrings__BeOk`; значения из переменных окружения имеют приоритет над `appsettings.*.json`. В Compose параметры PostgreSQL можно переопределить через `BEOK_DB_NAME`, `BEOK_DB_USER` и `BEOK_DB_PASSWORD`.

Локальные тесты:

```powershell
dotnet test BeOk.slnx
```

Интеграционные тесты API запускают PostgreSQL через Testcontainers, поэтому нужен доступный Docker Engine. Вся доменная логика (журнал, аналитика, план восстановления, check-in) покрыта C#-тестами; отдельного JavaScript-тестового набора у frontend нет — он работает как тонкий клиент.

### Структура ASP.NET Core API

API оформлен как обычный ASP.NET Core Web API с контроллерами:

```text
src/BeOk.Api/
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

Frontend не выполняет доменных расчётов. API отдаёт готовые данные через следующие endpoints:

- `GET/POST/DELETE /api/energy-events` — журнал событий;
- `GET /api/energy-insights` — недельная сводка, паттерны, quick wins и приоритезированные действия;
- `GET/POST /api/recovery-plan` — активный план восстановления;
- `GET/POST /api/recovery-checkins` — ежедневный check-in и его история.

План восстановления (`RecoveryPlan`) и check-in (`RecoveryCheckIn`) хранятся в PostgreSQL; дневная адаптация плана вычисляется на сервере и не увеличивает нагрузку. Данные прежнего `localStorage` не импортируются.

Тестовые зависимости управляются NuGet в `tests/BeOk.Api.Tests/BeOk.Api.Tests.csproj`. Unit-тесты сервисов используют EF Core InMemory, доменные расчёты покрыты отдельными unit-тестами, а тестовые проверки написаны на `FluentAssertions`; API integration tests запускают настоящий PostgreSQL через Testcontainers.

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
