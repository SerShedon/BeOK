# Spec Delta

## Purpose

Зафиксировать локальный runtime после переноса восстановления и check-in на сервер: в репозитории не остаётся JavaScript-доменного backend, а Node.js используется только для статики и proxy.

## MODIFIED Requirements

### Requirement: Контейнерный запуск локального прототипа
Проект ДОЛЖЕН предоставлять Docker Compose-сервисы для frontend, ASP.NET Core API и PostgreSQL. Frontend ДОЛЖЕН быть доступен на локальном порту, API — только через loopback-публикацию, а PostgreSQL — только внутри Compose-сети. Всё серверное состояние (журнал, план восстановления, check-in) хранится в PostgreSQL.

#### Scenario: Запуск полного локального окружения
- **WHEN** разработчик выполняет `docker compose up --build -d` из корня репозитория
- **THEN** запускаются frontend, API и PostgreSQL, frontend доступен на `http://127.0.0.1:4173`, а API ожидает готовности PostgreSQL перед стартом frontend

#### Scenario: Проверка доступности сервисов
- **WHEN** выполняются health checks Compose
- **THEN** frontend проверяется HTTP-запросом, API проверяет доступность базы через `/health/ready`, а PostgreSQL проверяется через `pg_isready`

#### Scenario: Сохранение серверного состояния
- **WHEN** разработчик выполняет обычный `docker compose down`
- **THEN** именованный volume PostgreSQL сохраняется, и события журнала, план восстановления и check-in доступны после последующего запуска

#### Scenario: Явный сброс локальной базы
- **WHEN** разработчик осознанно выполняет `docker compose down -v`
- **THEN** volume PostgreSQL удаляется, а следующий запуск создаёт пустую базу и применяет миграции заново

#### Scenario: Запуск без Docker
- **WHEN** разработчик запускает `node server.mjs` без переопределения хоста и порта
- **THEN** frontend доступен по адресу `127.0.0.1:4173`, а прокси использует API `http://127.0.0.1:5080` либо адрес из `API_URL`

### Requirement: Отсутствие JavaScript-доменного backend в runtime
Локальный runtime НЕ ДОЛЖЕН содержать JavaScript-реализацию доменных операций восстановления, check-in и их хранилища.

#### Scenario: План и check-in не хранятся в браузере
- **WHEN** разработчик проверяет runtime после миграции восстановления и check-in
- **THEN** их хранение и логика находятся на ASP.NET Core + PostgreSQL, а клиентского хранилища для них нет

#### Scenario: Тестирование доменной логики
- **WHEN** запускаются автоматические тесты проекта
- **THEN** сценарии плана восстановления и check-in проверяются в C#-тестах (`dotnet test`), а не в JavaScript
