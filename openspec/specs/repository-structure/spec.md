# repository-structure Specification

## Purpose

Определить структуру репозитория BeOK по сервисам: каждый сервис имеет свои `frontend`, `api` и тесты.

## Requirements

### Requirement: Структура «сервис → слои»
Репозиторий ДОЛЖЕН хранить исходники сервисов в `src/<service>/frontend` и `src/<service>/api`, а тесты — в `tests/<service>/frontend` и `tests/<service>/api`.

#### Scenario: Существующий сервис energy
- **WHEN** открывается репозиторий
- **THEN** frontend лежит в `src/energy/frontend`, backend — в `src/energy/api`, тесты backend — в `tests/energy/api`

#### Scenario: Добавление нового сервиса
- **WHEN** добавляется сервис `<new>`
- **THEN** он получает `src/<new>/frontend`, `src/<new>/api` и `tests/<new>/frontend`, `tests/<new>/api` без изменения структуры корня

### Requirement: Имена .NET-проектов соответствуют сервису
Проект backend сервиса `energy` ДОЛЖЕН называться `BeOk.Energy.Api` (а тесты — `BeOk.Energy.Api.Tests`), а его namespace — `BeOk.Energy.Api.*`.

#### Scenario: Переименование проекта
- **WHEN** выполняется сборка решения `BeOk.slnx`
- **THEN** собираются проекты `BeOk.Energy.Api` и `BeOk.Energy.Api.Tests`, а ранее выпущенные миграции сохраняют исторические имена сущностей EF. Само переименование проектов не меняет схему БД.
