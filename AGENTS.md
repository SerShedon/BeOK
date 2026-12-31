# BeOK — текущий статус проекта

## Что зафиксировано на данный момент

- Сейчас разрабатывается концепт приложения (MVP-концепция и проверка подходов).
- Текущая реализация прототипа: Vue 3 SPA (Vite + SFC + TypeScript + Pinia), типовая сборка в `dist/`. Исходники разнесены по сервисам: `src/energy/frontend` (SPA + `package.json`, `server.mjs`, `Dockerfile`) и `src/energy/api` (ASP.NET Core API, `BeOk.Energy.Api`); тесты — `tests/energy/api` (`BeOk.Energy.Api.Tests`) и `tests/energy/frontend` (Pinia и API-клиент). Новый сервис добавляется как `src/<service>/{frontend,api}` + `tests/<service>/{frontend,api}`.
- Локальный запуск: из `src/energy/frontend/` — `npm ci`, `npm run build`, `node server.mjs` (раздаёт `dist/` и проксирует `/api`); dev-режим — `npm run dev` (Vite proxy); также доступен Docker Compose (`compose.yaml`).
- Быстрый архитектурный обзор проекта ведётся в `docs/architecture-overview.md`.
- Архитектурные схемы разделены: `docs/architecture-mvp.md` описывает локальный MVP, `docs/architecture-target.md` — целевое масштабируемое видение; `docs/architecture-diagrams.md` служит индексом.
- Обоснование выбора технологий, альтернатив и условий пересмотра ведётся в `docs/architecture.md`.
- Локальный стек наблюдаемости: ASP.NET Core API инструментирован через OpenTelemetry (метрики + логи по OTLP) → OTel Collector → Prometheus (метрики) и Loki (логи); Grafana с дашбордом «BeOK API». UI только на loopback (Grafana `127.0.0.1:3001`, Prometheus `127.0.0.1:9090`); Loki наружу не публикуется. Инструментация включается флагом `Observability:Enabled` (по умолчанию вне Docker выключена). Loki — локальный инструмент, целевой production-лог-бэкенд — Graylog. Решение и условия пересмотра — в `docs/adr/0001-local-observability-stack.md`.
- Аутентификация реализована через **Keycloak** (OIDC): SPA входит через `keycloak-js` (public client + PKCE), API валидирует JWT (issuer/audience/роль `user`), пользователи синхронизируются в таблицу `users` по `sub`, доменные данные разделены по `OwnerId`, первичные ключи — UUIDv7. Аутентификация отключается флагом `Authentication:Enabled` (вне Docker `false`, в Docker `true`; в `Testing` — тестовая схема). Решение — `docs/adr/0002-authentication-keycloak.md`.
- Целевой системный дизайн и эксплуатационные требования ведутся в `docs/system-design.md`: 100 млн пользователей за всё время, 20 млн MAU, 5 млн DAU, 99.99% доступности; первый рынок — Россия, production-план — Yandex Cloud, будущие рынки — Европа и США.

## Важно

- Целевая архитектура в `docs/architecture-target.md` и технологии в `docs/architecture.md` — архитектурное видение/предложения, а не описание уже реализованного production-стека и не утверждение о готовности к высокой нагрузке.
- Добавлять технологии и мигрировать прототип только в рамках явно поставленных задач; уточнять требования и проверять необходимость решений по мере развития проекта.
- Архитектура, инфраструктура и целевые показатели нагрузки могут уточняться после проверки концепта.

## OpenSpec workflow

- Проект ведется по OpenSpec: источник требований и задач находится в `openspec/`.
- Завершённые changes энергобаланса и восстановления, контейнеризации локального прототипа, .NET API журнала, серверной аналитики, переноса плана восстановления/check-in на C#, миграции frontend на Vue 3, локального стека наблюдаемости, CI/Dependabot, Keycloak, реорганизации сервисов и исправлений MVP находятся в `openspec/changes/archive/`. Опрос доступен в «Самооценке». Панель помощи отложена и отключена. См. [границы MVP](docs/assessment.md).
- Локальный MVP уже переведён на C#-backend с тонким frontend: журнал, недельная аналитика (`/api/energy-insights`), план восстановления (`/api/recovery-plan`) и check-in (`/api/recovery-checkins`) хранятся и рассчитываются на сервере; `energy.mjs`/`api.mjs` удалены, `server.mjs` — только статика (`dist/`) и proxy.
- При реализации сначала актуализируются/проверяются spec-артефакты change, затем закрываются пункты tasks с отметкой выполнения.
- CI: GitHub Actions (`.github/workflows/ci.yml`) на каждый push/PR в `master` — джобы `frontend` (test+typecheck+build), `browser` (Playwright + axe + Keycloak), `visual` (снимки Windows), `backend` (build), `tests` (dotnet test), `validate` (`docker compose config --quiet`, `dotnet format --verify-no-changes`). Dependabot (`.github/dependabot.yml`) еженедельно проверяет nuget/npm/github-actions/docker. CD (образы/деплой) — отложен. Стиль: `.gitattributes` (`* text=auto eol=lf`), поэтому локально `dotnet format BeOk.slnx --verify-no-changes` совпадает с CI.

## Интерфейс RPG

Сценарии описаны в [карте разделов](docs/rpg-transition.md). Проверять навигацию на мобильном и широком экранах.

## Демонстрационный режим

- Из `src/energy/frontend` — `npm run demo` после `npm ci`. Изолированный хост `tools/energy-demo` на 127.0.0.1:5199, временный PostgreSQL через Testcontainers. Инструкция и замеры — `docs/demo-ux.md`.

## Браузерные тесты

- Из `tests/energy/frontend/e2e` — `npm test`, `npm run test:auth`, `npm run test:visual` (Windows). Установка, окружения и обновление эталонов описаны в `docs/browser-tests.md`.

## Проектные навыки

Для полного цикла используй [`$beok-feature`](.agents/skills/beok-feature/SKILL.md). Например, «Реализуй указанную активную спеку, проверь архитектуру и прогони затронутые тесты». Для проверки без правок — «Проверь готовность daily-state-and-effects к архиву, ничего не меняй».

Для точечной работы выбери навык из `.agents/skills/<имя>/SKILL.md`. Если клиент не распознаёт вызов через `$`, открой файл напрямую. Для экономии контекста передай одну область, базу сравнения, сценарий и ожидаемый результат. Примеры заданий для текущей ветки:

- `$beok-development` Исправь согласованный сценарий из OpenSpec, добавь регрессионный тест и проверь итоговый diff по [инженерным принципам](.agents/skills/beok-development/references/principles.md).
- `$beok-architecture` Проверь backend в diff master...HEAD. Проследи запись и чтение дня двумя владельцами. Только ревью, укажи строки и последствия. Другие доступные области — frontend и infra.
- `$beok-test-api` Проверь DailyStateTests на границе 120 и 121 минуты. Добавь недостающий случай и запусти класс.
- `$beok-test-frontend` Проверь повтор запроса после 401 в api/client.ts. Сверь с тестами и запусти npm test для SPA.
- `$beok-ui` Проверь отступы, стрелки, переносы и фокус при ширине 375, 946 и 1280 px.
- `$beok-ux` Проверь понятность действий, число шагов и безопасную отмену.
- `$beok-test-browser` Проверь сохранение XP при переходе между разделами и после перезагрузки.
- `$beok-test-infra` Проверь Compose и соответствие путей сборки в CI без запуска стека.

Для самопроверки сопоставь итоговый diff с одним требованием OpenSpec. Назови проверенный сценарий, фактический результат и оставшиеся риски.

## Локальная проверка тестов

- Через терминал: `dotnet test BeOk.slnx` (unit-тесты на InMemory и интеграционные на Testcontainers).
- Через VS Code Tasks: `Run .NET tests`.
- Ожидаемый результат: все тесты проходят (`Passed!`, без `Failed`).
- Проверка frontend из `src/energy/frontend/` — `npm test`, `npm run typecheck` и `npm run build`.
