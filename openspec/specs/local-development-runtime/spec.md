# Спецификация локального окружения разработки

## Purpose

Задать порядок запуска и проверки существующего браузерного прототипа BeOK в локальном контейнере, не подразумевая серверное хранение данных или готовность к production.

## Requirements

### Requirement: Контейнерный запуск локального прототипа
Проект ДОЛЖЕН предоставлять Docker Compose-сервисы для frontend (Vue 3 SPA, собранная через Vite в `dist/`), ASP.NET Core API и PostgreSQL. Frontend ДОЛЖЕН быть доступен на локальном порту, API — только через loopback-публикацию, а PostgreSQL — только внутри Compose-сети. Всё серверное состояние (журнал, аналитика, план восстановления, check-in) хранится в PostgreSQL.

#### Scenario: Запуск полного локального окружения
- **WHEN** разработчик выполняет `docker compose up --build -d` из корня репозитория
- **THEN** запускаются frontend, API и PostgreSQL, frontend доступен на `http://127.0.0.1:4173`, а API ожидает готовности PostgreSQL перед стартом frontend

#### Scenario: Проверка доступности сервисов
- **WHEN** выполняются health checks Compose
- **THEN** frontend проверяется HTTP-запросом, API проверяет доступность базы через `/health/ready`, а PostgreSQL проверяется через `pg_isready`

#### Scenario: Запуск прототипа через Compose
- **WHEN** разработчик выполняет `docker compose up --build` из корня репозитория
- **THEN** Compose собирает и запускает frontend (build-стадия Vite → `dist/`), API и PostgreSQL, а frontend доступен на локальном порту 4173

#### Scenario: Проверка health check прототипа
- **WHEN** выполняется health check контейнера frontend после запуска
- **THEN** Compose подтверждает, что контейнер отвечает на HTTP-запрос и healthy

#### Scenario: Сохранение серверного состояния
- **WHEN** разработчик выполняет обычный `docker compose down`
- **THEN** именованный volume PostgreSQL сохраняется, и события журнала, план восстановления и check-in доступны после последующего запуска

#### Scenario: Явный сброс локальной базы
- **WHEN** разработчик осознанно выполняет `docker compose down -v`
- **THEN** volume PostgreSQL удаляется, а следующий запуск создаёт пустую базу и применяет миграции заново

#### Scenario: Запуск без Docker
- **WHEN** разработчик запускает `node server.mjs` без переопределения хоста и порта (предварительно собрав `dist/` через `npm run build`)
- **THEN** frontend доступен по адресу `127.0.0.1:4173` из `dist/` (с SPA-fallback на `index.html`), а прокси использует API `http://127.0.0.1:5080` либо адрес из `API_URL`

#### Scenario: Dev-режим фронтенда через Vite
- **WHEN** разработчик запускает `npm run dev`
- **THEN** Vite поднимает dev-сервер и проксирует `/api` на API (`API_URL` или `http://127.0.0.1:5080`)

#### Scenario: Сборка фронтенда
- **WHEN** разработчик выполняет `npm run build`
- **THEN** Vite собирает Vue 3 SFC/TS/Pinia в `dist/` без ошибок типизации

### Requirement: Отсутствие JavaScript-доменного backend в runtime
Локальный runtime НЕ ДОЛЖЕН содержать JavaScript-реализацию доменных операций восстановления, check-in и их хранилища.

#### Scenario: План и check-in не хранятся в браузере
- **WHEN** разработчик проверяет runtime после миграции восстановления и check-in
- **THEN** их хранение и логика находятся на ASP.NET Core + PostgreSQL, а клиентского хранилища для них нет

#### Scenario: Тестирование доменной логики
- **WHEN** запускаются автоматические тесты проекта
- **THEN** сценарии плана восстановления и check-in проверяются в C#-тестах (`dotnet test`), а не в JavaScript

### Requirement: Аналитика энергобаланса вычисляется на сервере
Локальный runtime НЕ ДОЛЖЕН содержать JavaScript-расчётов периода, агрегации событий, quick wins и приоритезированных действий; они вычисляются ASP.NET Core и отдаются через `/api/energy-insights`.

#### Scenario: Интерфейс получает готовую аналитику
- **WHEN** интерфейсу нужны сводка, паттерны, quick wins или действия
- **THEN** они приходят из `GET /api/energy-insights`, а не вычисляются на клиенте

#### Scenario: Node.js не выполняет доменных расчётов
- **WHEN** разработчик проверяет Node.js-часть runtime
- **THEN** она содержит только раздачу статики и проксирование `/api`, без расчётов энергобаланса

#### Scenario: Аналитика покрыта C#-тестами
- **WHEN** запускаются автоматические тесты проекта
- **THEN** сценарии недельной сводки, quick wins и приоритезированных действий проверяются в C#-тестах (`dotnet test`), а не в JavaScript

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

### Requirement: Локальный стек наблюдаемости в Compose
Локальный Docker Compose ДОЛЖЕН дополнительно поднимать сервисы наблюдаемости (OTel Collector, Prometheus, Grafana, Loki) рядом с frontend, API и PostgreSQL, не нарушая основной поток.

#### Scenario: Запуск с наблюдаемостью
- **WHEN** разработчик выполняет `docker compose up --build -d`
- **THEN** поднимаются frontend, API, PostgreSQL и сервисы наблюдаемости; UI наблюдаемости доступен только на loopback-портах

#### Scenario: Основной поток не зависит от наблюдаемости
- **WHEN** сервисы наблюдаемости недоступны или перезапускаются
- **THEN** frontend и API продолжают обслуживать пользовательские запросы, а сбой экспорта телеметрии не приводит к ошибке запросов API

### Requirement: Keycloak в локальном окружении
Локальный Docker Compose ДОЛЖЕН поднимать Keycloak рядом с frontend, API и PostgreSQL и импортировать realm `beok` из версионируемого JSON.

#### Scenario: Запуск с аутентификацией
- **WHEN** разработчик выполняет `docker compose up --build -d`
- **THEN** поднимаются Keycloak (loopback-порт) и realm `beok`, а frontend/API используют его для входа и проверки токена

#### Scenario: Realm как код
- **WHEN** контейнер Keycloak стартует впервые
- **THEN** realm `beok` (клиент `beok-frontend`, роль `user`, тестовый пользователь) импортируется из `keycloak/realm/beok-realm.json`
