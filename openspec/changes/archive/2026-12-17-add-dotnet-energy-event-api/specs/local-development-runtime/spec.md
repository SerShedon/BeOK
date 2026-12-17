# Spec Delta

## Purpose

Расширить локальное окружение прикладным ASP.NET Core API и PostgreSQL, сохранив статический frontend и loopback-границу доступа, и зафиксировать структуру .NET API, стиль C# и документацию доменной модели.

## ADDED Requirements

### Requirement: Поддерживаемая структура .NET API
Проект ДОЛЖЕН использовать структуру ASP.NET Core Web API с контроллерами, отдельным application service и конфигурацией окружений. `Program.cs` ДОЛЖЕН содержать только композицию приложения, middleware и запуск инфраструктуры.

#### Scenario: Добавление нового HTTP endpoint
- **WHEN** разработчик добавляет endpoint к API
- **THEN** routing и HTTP behavior размещаются в контроллере, а `Program.cs` не разрастается реализацией обработчика

### Requirement: Единый стиль C#
Проект ДОЛЖЕН содержать репозиторное правило `.editorconfig`: параметры и локальные переменные используют `camelCase`, публичные типы и члены — `PascalCase`, приватные поля — `_camelCase`, а namespace declarations используют file-scoped style.

#### Scenario: Правила C# соблюдаются в исходниках
- **WHEN** разработчик добавляет или изменяет C#-файл API
- **THEN** именование параметров, членов и namespace соответствует правилам `.editorconfig`, а форматирование проверяется сборкой

### Requirement: Поля EnergyEvent документированы
Публичные свойства доменной сущности `EnergyEvent` ДОЛЖНЫ иметь XML-описания назначения, ограничений и nullable semantics поля.

#### Scenario: Публичные свойства EnergyEvent имеют XML-описания
- **WHEN** разработчик открывает доменную сущность `EnergyEvent`
- **THEN** каждое публичное свойство сопровождается XML-комментарием с назначением и ограничениями поля

## MODIFIED Requirements

### Requirement: Контейнерный запуск локального прототипа
Проект ДОЛЖЕН предоставлять Docker Compose-сервисы для frontend, ASP.NET Core API и PostgreSQL. Frontend ДОЛЖЕН быть доступен на локальном порту, API — только через loopback-публикацию, а PostgreSQL — только внутри Compose-сети.

#### Scenario: Запуск полного локального окружения
- **WHEN** разработчик выполняет `docker compose up --build -d` из корня репозитория
- **THEN** запускаются frontend, API и PostgreSQL, frontend доступен на `http://127.0.0.1:4173`, а API ожидает готовности PostgreSQL перед стартом frontend

#### Scenario: Проверка доступности сервисов
- **WHEN** выполняются health checks Compose
- **THEN** frontend проверяется HTTP-запросом, API проверяет доступность базы через `/health/ready`, а PostgreSQL проверяется через `pg_isready`

#### Scenario: Запуск прототипа через Compose
- **WHEN** разработчик выполняет `docker compose up --build` из корня репозитория
- **THEN** Compose собирает образы и запускает frontend, API и PostgreSQL, а frontend доступен на локальном порту 4173

#### Scenario: Проверка доступности приложения
- **WHEN** выполняется health check контейнера frontend и HTTP-сервер отвечает
- **THEN** Compose сообщает, что контейнер приложения работает исправно

#### Scenario: Сохранение серверного журнала
- **WHEN** разработчик выполняет обычный `docker compose down`
- **THEN** именованный volume PostgreSQL сохраняется, и события журнала доступны после последующего запуска

#### Scenario: Явный сброс локальной базы
- **WHEN** разработчик осознанно выполняет `docker compose down -v`
- **THEN** volume PostgreSQL удаляется, а следующий запуск создаёт пустую базу и применяет миграции заново

#### Scenario: Запуск без Docker
- **WHEN** разработчик запускает `node server.mjs` без переопределения хоста и порта
- **THEN** frontend доступен по адресу `127.0.0.1:4173`, а прокси журнала использует API `http://127.0.0.1:5080` либо адрес из `API_URL`

#### Scenario: Хранение данных прототипа в браузере
- **WHEN** пользователь записывает данные вне серверного журнала (цели восстановления, check-in)
- **THEN** приложение продолжает хранить их в `localStorage` браузера
