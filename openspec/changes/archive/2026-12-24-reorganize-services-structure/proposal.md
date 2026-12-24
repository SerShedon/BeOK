# Proposal

## Why

Сейчас frontend (Vue SPA) лежит прямо в `src/` вперемешку с корневыми конфигами (`package.json`, `vite.config.ts`, `tsconfig.json`, `index.html`, `server.mjs`, `Dockerfile`), backend — в `src/BeOk.Api/`, тесты — в `tests/BeOk.Api.Tests/`. Frontend и backend не привязаны к конкретному сервису, поэтому добавить второй сервис (§ в будущем) со своими frontend/backend/тестами и фиче-спеками некуда — пришлось бы изобретать структуру заново и разносить общий `src/`.

Приводим репозиторий к структуре «сервис → слои»: `src/energy/frontend`, `src/energy/api`, `tests/energy/frontend`, `tests/energy/api`. Имя сервиса `energy` соответствует домену (энергобаланс и восстановление). Новый сервис добавляется по тому же правилу: `src/<service>/{frontend,api}` и `tests/<service>/{frontend,api}`.

Заодно переименовываем .NET-проекты в `BeOk.Energy.Api` / `BeOk.Energy.Api.Tests` (и соответствующие namespace в коде), чтобы имя проекта совпадало с путём сервиса.

## What Changes

- **Структура по сервисам:**
  - `src/energy/frontend/` — бывший корневой frontend (`App.vue`, `main.ts`, `styles.css`, `components/`, `stores/`, `api/`, `auth/`, `lib/`, `package.json`, `package-lock.json`, `vite.config.ts`, `tsconfig.json`, `index.html`, `env.d.ts`, `server.mjs`, `Dockerfile`).
  - `src/energy/api/` — бывший `src/BeOk.Api/` (со своим `Dockerfile`).
  - `tests/energy/frontend/` — новая папка под будущие frontend-тесты (пока пусто).
  - `tests/energy/api/` — бывший `tests/BeOk.Api.Tests/`.
- **Переименование .NET-проектов:** `BeOk.Api` → `BeOk.Energy.Api`, `BeOk.Api.Tests` → `BeOk.Energy.Api.Tests`; namespace в коде → `BeOk.Energy.Api.*` / `BeOk.Energy.Api.Tests`. Строковые имена сущностей в модели EF (`"BeOk.Api.Domain.EnergyEvent"` и т.п.) НЕ меняются.
- **Пути и конфиги:** `BeOk.slnx`, `compose.yaml` (build context/dockerfile), `.github/workflows/ci.yml` (working-directory), `.vscode/tasks.json`, `README.md`, `AGENTS.md`, `docs/architecture-mvp.md`, `package.json` (`name`).
- **Docker:** каждый сервис собирается из своего build context (`./src/energy/frontend` и `./src/energy/api`), Dockerfile самодостаточны.

## Capabilities

### New Capabilities
- `repository-structure`: структура репозитория по сервисам (`src/<service>/{frontend,api}`, `tests/<service>/{frontend,api}`).

### Modified Capabilities
- (none)

## Impact

- Переезд файлов: `src/*` (frontend) → `src/energy/frontend/`, `src/BeOk.Api/**` → `src/energy/api/**`, `tests/BeOk.Api.Tests/**` → `tests/energy/api/**`; корневые frontend-конфиги → `src/energy/frontend/`.
- Изменённые конфиги: `BeOk.slnx`, `compose.yaml`, `.github/workflows/ci.yml`, `.vscode/tasks.json`, `.vscode/launch.json`, `.dockerignore`, `package.json` (name), `appsettings` — без изменений.
- Документация: `README.md`, `AGENTS.md`, `docs/architecture-mvp.md`.
