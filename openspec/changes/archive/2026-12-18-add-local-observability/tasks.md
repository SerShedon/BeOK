# Tasks

## 1. Инструментация ASP.NET Core API через OpenTelemetry

- [x] 1.1 Добавить NuGet-пакеты: `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Instrumentation.Runtime`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`.
- [x] 1.2 Добавить typed-конфигурацию `ObservabilityOptions` (`Enabled`, `ServiceName`, `OtlpEndpoint`) в `Configuration/`.
- [x] 1.3 Реализовать регистрацию OTel (метрики ASP.NET Core/HttpClient/Runtime, логи OTLP, `UseOtlpExporter`) условно по `Observability:Enabled`; подключить в `AddBeOkApi`.
- [x] 1.4 Добавить `Observability` секции в `appsettings.json` (`Enabled=false`) и `appsettings.Docker.json` (`Enabled=true`), плюс env `OTEL_*` в Compose для API.

## 2. Конфигурация коллектора и хранилищ наблюдаемости

- [x] 2.1 Создать `observability/otel-collector/config.yml`: `otlp` receiver, `prometheus` exporter (`:8889`), exporter логов в Loki (`http://loki:3100/otlp`), pipelines (metrics/logs).
- [x] 2.2 Создать `observability/prometheus/prometheus.yml` со scrape-таргетом `otel-collector:8889`.
- [x] 2.3 Создать `observability/loki/loki-config.yml` (local filesystem storage, single-binary).
- [x] 2.4 Создать Grafana provisioning: `datasources.yml` (Prometheus + Loki) и папка дашбордов + `beok-api.json` (RPS, p95 latency, 5xx rate, панель логов API).

## 3. Compose

- [x] 3.1 Добавить сервисы `otel-collector`, `prometheus`, `grafana`, `loki` в `compose.yaml`; монтировать `observability/**` read-only; порты только на `127.0.0.1` (Grafana 3001, Prometheus 9090, Loki 3100).
- [x] 3.2 Указать API `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317`, `OTEL_SERVICE_NAME=beok-api` и `Observability__Enabled=true`.
- [x] 3.3 Проверить, что базовый `docker compose up --build -d` поднимает и сервисы наблюдаемости (и не ломает health основного потока).

## 4. Документация и ADR

- [x] 4.1 Создать `docs/adr/0001-local-observability-stack.md` (решение, альтернативы, условия пересмотра, Loki локально / Graylog target).
- [x] 4.2 Обновить `docs/architecture.md` (локальный стек реализован; Loki —dev, Graylog —target), `docs/architecture-mvp.md` (наблюдаемость), `docs/architecture-target.md` (уточнение), `docs/architecture-overview.md`, `README.md` (как открыть Grafana/Prometheus, какой дашборд).

## 5. Проверка

- [x] 5.1 `dotnet build BeOk.slnx` — сборка проходит.
- [x] 5.2 `dotnet test BeOk.slnx` — 55 passed (observability в `Testing` выключена).
- [x] 5.3 `docker compose up --build -d` — все сервисы healthy; Grafana на `127.0.0.1:3001` показывает дашборд с метриками и логами после запросов к API.
- [x] 5.4 Убедиться, что Prometheus видит таргет Collector как UP и API метрики присутствуют.
