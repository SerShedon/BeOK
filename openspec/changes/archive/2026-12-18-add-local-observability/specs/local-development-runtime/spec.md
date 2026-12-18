# local-development-runtime Specification

## ADDED Requirements

### Requirement: Локальный стек наблюдаемости в Compose
Локальный Docker Compose ДОЛЖЕН дополнительно поднимать сервисы наблюдаемости (OTel Collector, Prometheus, Grafana, Loki) рядом с frontend, API и PostgreSQL, не нарушая основной поток.

#### Scenario: Запуск с наблюдаемостью
- **WHEN** разработчик выполняет `docker compose up --build -d`
- **THEN** поднимаются frontend, API, PostgreSQL и сервисы наблюдаемости; UI наблюдаемости доступен только на loopback-портах

#### Scenario: Основной поток не зависит от наблюдаемости
- **WHEN** сервисы наблюдаемости недоступны или перезапускаются
- **THEN** frontend и API продолжают обслуживать пользовательские запросы, а сбой экспорта телеметрии не приводит к ошибке запросов API
