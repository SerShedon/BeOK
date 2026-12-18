# local-development-runtime Specification

## MODIFIED Requirements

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

#### Scenario: Запуск без Docker
- **WHEN** разработчик запускает `node server.mjs` без переопределения хоста и порта (предварительно собрав `dist/` через `npm run build`)
- **THEN** frontend доступен по адресу `127.0.0.1:4173` из `dist/`, а прокси использует API `http://127.0.0.1:5080` либо адрес из `API_URL`

#### Scenario: Dev-режим фронтенда через Vite
- **WHEN** разработчик запускает `npm run dev`
- **THEN** Vite поднимает dev-сервер и проксирует `/api` на API (`API_URL` или `http://127.0.0.1:5080`)
