# Design

## Context

Локальный MVP: Vue 3 SPA → `server.mjs` (статика + proxy `/api`) → ASP.NET Core API → PostgreSQL. Наблюдаемость сейчас: `dotnet`-логи в stdout и health-check `/health/ready`. `docs/architecture.md` описывает целевое направление (OpenTelemetry, Prometheus/Grafana, логи; Graylog как target, Loki как локальный эксперимент), но в коде и compose его нет.

Цель change'а — реализовать **локальный** стек наблюдаемости в Compose и инструментировать API через OpenTelemetry, не превращая прототип в production и не ломая тесты.

## Goals / Non-Goals

**Goals:**

- Инструментировать ASP.NET Core API через OpenTelemetry (метрики + логи, OTLP).
- Поднять в Compose OTel Collector, Prometheus, Grafana, Loki.
- Дать базовый дашборд Grafana (RPS, latency, ошибки) и панель логов.
- Сделать observability отключаемой (`Observability:Enabled`), по умолчанию выключенной вне Docker.
- Зафиксировать в документации фактический локальный стек и границу «Loki локально, Graylog в target».

**Non-Goals:**

- Не делать production-топологию (HA, retention-политики, алерты, SLO).
- Не добавлять трассировки (traces) — по `docs/architecture.md` подключать позже, когда появятся несколько сервисов/асинхронные цепочки.
- Не менять целевой лог-бэкенд: Graylog остаётся target-решением.
- Не заменять health-check и не менять API-контракты.
- Не инструментировать frontend (по политике приватности клиентскую телеметрию не включаем).
- Не подключать Kubernetes/микросервисы.

## Decisions

1. **Инструментация API через OpenTelemetry.** Пакеты `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Instrumentation.Runtime`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`. Метрики: ASP.NET Core (запросы/ошибки/задержка), HttpClient, runtime. Логи: OTLP-экспортёр (`AddOpenTelemetry().UseOtlpExporter()` для metrics/logs), с OTel-обогащением и correlation-полями. Экспорт по OTLP на `OTEL_EXPORTER_OTLP_ENDPOINT` (Collector).

2. **Включаемость через конфиг, а не «всегда».** `Observability:Enabled` в `appsettings.json` = `false`, в `appsettings.Docker.json` = `true`. Регистрация всего OTel происходит только при `Enabled=true`. В тестах (`UseEnvironment("Testing")`) конфиг не содержит `true`, поэтому OTel не активен и тесты не зависят от Collector. Экспортёр читается из стандартных `OTEL_EXPORTER_OTLP_ENDPOINT`/`OTEL_SERVICE_NAME`.

3. **OTel Collector как точка сборки.** API экспортирует OTLP (grpc/http) в Collector; Collector:
   - `otlp` receiver;
   - `prometheus` exporter на `:8889` (Prometheus скрейпит Collector);
   - `otlphttp` (или `loki`) exporter для логов в Loki `:3100/otlp`.
   Так приложение не привязано напрямую к Prometheus/Loki, и при смене backend меняется только конфиг коллектора (совпадает с принципом `docs/architecture.md`: «приложение не связывается напрямую с Loki/Graylog»).

4. **Prometheus скрейпит Collector** (`observability/prometheus/prometheus.yml`, target `otel-collector:8889`), retention по умолчанию для локалки.

5. **Grafana с провижном.** `observability/grafana/provisioning/datasources/datasources.yml` — Prometheus и Loki datasources; `observability/grafana/provisioning/dashboards/` + JSON-дашборд `beok-api.json` (RPS, p95 latency, 5xx rate, логи API). Анонимный доступ для локального удобства (только loopback-порт).

6. **Loki локально, Graylog в target.** В `docs/architecture.md` приоритет Graylog в production сохраняется; Loki остаётся локальным экспериментом/читаемым в Grafana. Никаких изменений в целевой архитектуре в сторону замены Graylog.

7. **Порты только на loopback** (`127.0.0.1:`), как у остальных сервисов. Prometheus `9090`, Grafana `3001` (чтобы не конфликтовать с 3000), Loki `3100`, Collector `4317/4318` (можно не публиковать наружу, внутренние).

8. **Конфигурация в каталоге `observability/`**, а не разбросана по корню. `compose.yaml` монтирует эти файлы в контейнеры (read-only).

9. **ADR.** Добавить `docs/adr/0001-local-observability-stack.md` с решением, альтернативами и условиями пересмотра; обновить `docs/architecture.md` (локальный стек реализован, условия) и `docs/architecture-mvp.md` (раздел «Локальная наблюдаемость»).

## Risks / Trade-offs

- **Дополнительные контейнеры утяжеляют `docker compose up`.** Смягчение: сервисы без health-gate для основного потока (API не зависит от готовности Collector; экспорт OTLP асинхронный, ошибки экспорта не валят запросы), можно поднимать по профилю Compose (например `profiles: [observability]`) — по умолчанию не мешать.
- **OTel зависит от версий пакетов под net10.0.** Смягчение: использовать актуальные OpenTelemetry пакеты, совместимые с .NET 10; проверить сборкой.
- **Шум в логах / кардинальность метрик.** Смягчение: не добавлять высококардинальные теги и персональные данные; стандартные ASP.NET Core метрики.
- **Тесты могут начать зависеть от OTel.** Смягчение: флаг `Observability:Enabled=false` по умолчанию вне Docker; тесты уже в `Testing`.
- **Локальный Loki может расходиться с Graylog-ориентированной документацией.** Смягчение: явно зафиксировать в ADR и docs, что Loki — локальный, Graylog — target.

## Compatibility

- API-контракты и health checks не меняются.
- `docker compose up --build -d` продолжает поднимать frontend/API/PostgreSQL; сервисы наблюдаемости добавляются рядом (по умолчанию или профилем — см. tasks).
- `dotnet test BeOk.slnx` не затрагивается (observability выключена в `Testing`).
- Локальный запуск `dotnet run` без Docker не требует Collector (экспорт не активен, пока `Observability:Enabled=false`).
