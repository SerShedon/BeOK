# Tasks

## 1. Структура папок

- [x] 1.1 Создать `src/energy/frontend/`, `src/energy/api/`, `tests/energy/frontend/`, `tests/energy/api/`.
- [x] 1.2 Переместить frontend (`src/App.vue`, `main.ts`, `styles.css`, `components/`, `stores/`, `api/`, `auth/`, `lib/`, корневые `package.json`, `package-lock.json`, `vite.config.ts`, `tsconfig.json`, `index.html`, `env.d.ts`, `server.mjs`, `Dockerfile`) в `src/energy/frontend/`.
- [x] 1.3 Переместить backend `src/BeOk.Api/**` в `src/energy/api/`, переименовать `BeOk.Api.csproj` → `BeOk.Energy.Api.csproj`.
- [x] 1.4 Переместить `tests/BeOk.Api.Tests/**` в `tests/energy/api/`, переименовать `BeOk.Api.Tests.csproj` → `BeOk.Energy.Api.Tests.csproj`.
- [x] 1.5 Добавить `tests/energy/frontend/` (пусто/README), чтобы git отслеживал папку.

## 2. Переименование проектов и namespace

- [x] 2.1 В `src/energy/api/**/*.cs` заменить `BeOk.Api` → `BeOk.Energy.Api` (namespace, using), КРОМЕ строк модели в миграциях (`"BeOk.Api.Domain.*`).
- [x] 2.2 В `tests/energy/api/**/*.cs` заменить `BeOk.Api` → `BeOk.Energy.Api` (`namespace`, `using`, `BeOk.Api.Tests` → `BeOk.Energy.Api.Tests`).
- [x] 2.3 Проверить, что строки EF «BeOk.Api.Domain.*» в миграциях остались нетронутыми.

## 3. Конфиги и пути

- [x] 3.1 `BeOk.slnx`: пути `src/energy/api/BeOk.Energy.Api.csproj`, `tests/energy/api/BeOk.Energy.Api.Tests.csproj`.
- [x] 3.2 `tests/energy/api/BeOk.Energy.Api.Tests.csproj`: `ProjectReference` → `..\..\..\src\energy\api\BeOk.Energy.Api.csproj`.
- [x] 3.3 `compose.yaml`: `beok` build context `./src/energy/frontend`; `api` build context `./src/energy/api` + dockerfile `Dockerfile`.
- [x] 3.4 `src/energy/api/Dockerfile`: пути COPY/publish/ENTRYPOINT (`BeOk.Energy.Api.dll`).
- [x] 3.5 `.github/workflows/ci.yml`: `working-directory: src/energy/frontend` для npm-команд.
- [x] 3.6 `.vscode/tasks.json` и `.vscode/launch.json`: путь к `server.mjs`/dist.
- [x] 3.7 `tsconfig.json`, `vite.config.ts` — проверить, что работают из `src/energy/frontend/` (include/root).
- [x] 3.8 `package.json` / `package-lock.json` — `name` → `beok-energy-frontend` (по желанию).

## 4. Документация

- [x] 4.1 `README.md`: пути (`src/energy/frontend`, `src/energy/api`, `tests/energy/api`), команды (`npm *` из `src/energy/frontend`, `dotnet run --project src/energy/api`).
- [x] 4.2 `AGENTS.md`: структура репозитория.
- [x] 4.3 `docs/architecture-mvp.md`: путь `src/energy/api/`.

## 5. Проверка

- [x] 5.1 `dotnet build BeOk.slnx` и `dotnet test BeOk.slnx` (60) — зелёные.
- [x] 5.2 `dotnet format BeOk.slnx --verify-no-changes` — чисто.
- [x] 5.3 В `src/energy/frontend`: `npm ci`, `npm run typecheck`, `npm run build` — успешно.
- [x] 5.4 `docker compose config --quiet` — успешно.
- [x] 5.5 CI зелёный на master после push.
