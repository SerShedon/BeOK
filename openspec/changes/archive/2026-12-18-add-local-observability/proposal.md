# Proposal

## Why

Локальный MVP уже имеет тонкий Vue 3 frontend, ASP.NET Core API и PostgreSQL, но наблюдаемость ограничена `dotnet`-логами в stdout и health-check `/health/ready`. Нет метрик запросов/ошибок/задержек, нет централизованного просмотра логов и нет дашбордов. В документации (`docs/architecture.md`) observability описана как направление (OpenTelemetry, Prometheus/Grafana, логи), но в рантайме не реализована. Это затрудняет диагностику поведения API и демонстрацию подхода к наблюдаемости.

Change добавляет **локальный стек наблюдаемости** и инструментирует ASP.NET Core API через OpenTelemetry, сохраняя принцип «не добавлять инфраструктуру ради списка технологий»: стек нужен для обучения, проверки и демонстрации, а не как production-инсталляция.

## What Changes

- Инструментировать ASP.NET Core API через **OpenTelemetry**: метрики (ASP.NET Core, HttpClient, runtime) и логи (структурированные, через OTLP), с корреляцией.
- Добавить в `compose.yaml` сервисы: **OpenTelemetry Collector**, **Prometheus**, **Grafana**, **Loki** — только loopback-публикация UI-портов.
- **OTel Collector** принимает OTLP от API; метрики отдаёт Prometheus-экспортёром, логи отправляет в Loki.
- **Prometheus** скрейпит метрики коллектора; **Grafana** с провижном датасорсов (Prometheus + Loki) и базовым дашбордом API (RPS, latency, ошибки) и панелью логов.
- Конфигурация в отдельном каталоге `observability/` (collector, prometheus, loki, grafana provisioning + dashboard).
- Observability **отключаема** флагом `Observability:Enabled` (по умолчанию `false`, включена в Docker), чтобы не влиять на тесты (`Testing`).
- Обновить документацию: `docs/architecture.md`, `docs/architecture-mvp.md`, `docs/architecture-overview.md`, `docs/architecture-target.md`, `README.md` и добавить ADR `docs/adr/0001-local-observability-stack.md`.
- Зафиксировать: **Loki — локальный dev-инструмент**, целевым production-лог-бэкендом остаётся **Graylog**.

## Capabilities

### New Capabilities
- `observability-stack`: локальная наблюдаемость (OTel-инструментация API, Prometheus-метрики, Grafana-дашборды, Loki-логи через OTel Collector), отключаемая и не мешающая тестам.

### Modified Capabilities
- `local-development-runtime`: локальный Docker Compose дополнительно поднимает сервисы наблюдаемости (OTel Collector, Prometheus, Grafana, Loki).

## Impact

- `src/BeOk.Api/BeOk.Api.csproj` — новые NuGet-пакеты OpenTelemetry.
- `src/BeOk.Api/Extensions/ServiceCollectionExtensions.cs` (или новый `ObservabilityServiceCollectionExtensions.cs`) — регистрация OTel.
- `src/BeOk.Api/appsettings.json` (`Observability:Enabled=false`), `appsettings.Docker.json` (`true`).
- `compose.yaml` — новые сервисы и volume, env для API (`OTEL_*`).
- Новый каталог `observability/**` с конфигурацией и дашбордом.
- `docs/**`, `README.md`, новый `docs/adr/0001-local-observability-stack.md`.
- Backend-контракты и текущие 55 тестов не меняются; тесты работают с отключённой observability.
