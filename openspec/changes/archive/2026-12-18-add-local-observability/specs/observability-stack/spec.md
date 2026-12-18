# observability-stack Specification

## Purpose

Определить локальный стек наблюдаемости BeOK: инструментация ASP.NET Core API через OpenTelemetry, сбор метрик Prometheus, дашборды Grafana и централизованные логи через OTel Collector в Loki. Стек предназначен для локальной разработки/проверки, отключаем и не влияет на тесты; целевым production-лог-бэкендом остаётся Graylog.

## ADDED Requirements

### Requirement: Телеметрия API через OpenTelemetry
ASP.NET Core API ДОЛЖЕН экспортировать метрики и логи через OpenTelemetry по протоколу OTLP, когда наблюдаемость включена.

#### Scenario: Экспорт метрик и логов
- **WHEN** API запущен с `Observability:Enabled = true` и задан `OTEL_EXPORTER_OTLP_ENDPOINT`
- **THEN** метрики (ASP.NET Core, HttpClient, runtime) и структурированные логи экспортируются по OTLP в OTel Collector

#### Scenario: Наблюдаемость выключена вне Docker
- **WHEN** `Observability:Enabled = false` (значение по умолчанию в `appsettings.json`)
- **THEN** OTel-инструментация не регистрируется и приложение работает без Collector/Prometheus/Loki

### Requirement: Отключаемость и отсутствие влияния на тесты
Наблюдаемость ДОЛЖНА быть выключаемой конфигурацией и НЕ ДОЛЖНА требоваться для прохождения автотестов.

#### Scenario: Тесты без стека наблюдаемости
- **WHEN** выполняются интеграционные тесты в окружении `Testing` без `Observability:Enabled = true`
- **THEN** API поднимается и тесты проходят без OTel Collector, Prometheus, Grafana и Loki

### Requirement: Метрики в Prometheus через OTel Collector
Метрики API ДОЛЖНЫ попадать в Prometheus через OTel Collector.

#### Scenario: Prometheus скрейпит коллектор
- **WHEN** запущен локальный стек наблюдаемости
- **THEN** Prometheus скрейпит метрики у OTel Collector (prometheus exporter) и видит таргет как UP

#### Scenario: Метрики запросов доступны
- **WHEN** к API выполнены HTTP-запросы
- **THEN** в Prometheus присутствуют метрики частоты запросов, задержки и доли ошибок по API

### Requirement: Дашборды Grafana
Grafana ДОЛЖНА быть провижена датасорсами Prometheus и Loki и содержать базовый дашборд API.

#### Scenario: Открытие дашборда API
- **WHEN** разработчик открывает Grafana на локальном порту
- **THEN** доступны датасорс Prometheus и Loki и дашборд с панелями RPS, задержки, доли 5xx и панелью логов API

### Requirement: Централизованные логи через Loki
Логи API ДОЛЖНЫ доставляться в Loki через OTel Collector и быть доступны для поиска в Grafana.

#### Scenario: Логи видны в Grafana
- **WHEN** API пишет логи, а стек наблюдаемости запущен
- **THEN** логи API доступны в Loki и отображаются в панели Grafana с фильтрацией по сервису и времени

### Requirement: Приватность телеметрии
Телеметрия НЕ ДОЛЖНА содержать чувствительные персональные данные, текст дневника, ответы самооценки, токены и прямые идентификаторы пользователя.

#### Scenario: Отсутствие чувствительных данных
- **WHEN** разработчик проверяет метрики и логи
- **THEN** в них нет текста записей дневника, ответов самооценки, токенов, email и прямых идентификаторов пользователя

### Requirement: Локальная область применения Loki
Loki ДОЛЖЕН использоваться как локальный инструмент наблюдаемости, а целевым production-лог-бэкендом остаётся Graylog.

#### Scenario: Граница Loki и Graylog
- **WHEN** разработчик сверяет реализацию с архитектурной документацией
- **THEN** Loki описан как локальный/дев-инструмент, а Graylog сохраняется как целевое production-решение для логов
