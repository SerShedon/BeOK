# Design

## Context

Репозиторий `https://github.com/SerShedon/BeOK`, ветка `master`. Сейчас:
- frontend — корневые `App.vue`-конфиги + `src/{App.vue, main.ts, components, stores, api, auth, lib}`;
- backend — `src/BeOk.Api/` (`BeOk.Api.csproj`, `Program.cs`, `Domain/`, `Data/` с EF-миграциями, `Controllers/`, `Services/`, `Extensions/`, `Configuration/`, `Contracts/`, `Dockerfile`);
- тесты — `tests/BeOk.Api.Tests/` (`BeOk.Api.Tests.csproj`, xUnit + Testcontainers);
- решение — `BeOk.slnx` в корне; `compose.yaml`; `.github/workflows/ci.yml`.

## Goals / Non-Goals

**Goals**

- Структура «сервис → слой»: `src/energy/frontend`, `src/energy/api`.
- Тесты по сервисам: `tests/energy/frontend`, `tests/energy/api`.
- .NET-проекты и namespace переименованы под путь сервиса (`BeOk.Energy.Api`, `BeOk.Energy.Api.Tests`).
- Всё зелёное: `dotnet build/test`, `dotnet format`, `npm ci/typecheck/build`, `docker compose config`, CI.

**Non-Goals**

- Реального кода для `tests/energy/frontend` (фронтовых тестов пока нет) — только папка.
- Рефакторинг содержимого сервиса (перенос контроллеров/сервисов по подпапкам — не сейчас).
- CD/деплой.
- Переименование сущностей EF и строк модели в миграциях.

## Decisions

1. **Имена.** Сервис — `energy` (kebab-case, домен энергобаланса/восстановления). Слои — `frontend` / `api`. Тесты — `tests/<service>/frontend|backend`; при этом `backend`= `api` — используем `tests/energy/api` (симметрично `src/energy/api`), и `tests/energy/frontend`.
2. **Frontend переезжает целиком** в `src/energy/frontend/`: вcё, что было в корне для Vite (`package.json`, `package-lock.json`, `vite.config.ts`, `tsconfig.json`, `index.html`, `env.d.ts`, `server.mjs`, `Dockerfile`) + `src/*`. Пути в `tsconfig.json` (`include`) становятся относительно новой папки (или остаются `src/**`, если `root` не меняем — см. п.5).
3. **Backend переезжает целиком** в `src/energy/api/`: папка `src/BeOk.Api/` → `src/energy/api/`, файл проекта `BeOk.Api.csproj` → `BeOk.Energy.Api.csproj`.
4. **Переименование проекта и namespace.** `BeOk.Api` → `BeOk.Energy.Api`, `BeOk.Api.Tests` → `BeOk.Energy.Api.Tests`. Namespace в `.cs` (включая `using`), а также `namespace BeOk.Api.Data.Migrations` в файлах миграций. НЕ меняем:
   - строковые имена сущностей EF в снапшоте/дизайнере (`"BeOk.Api.Domain.EnergyEvent"`, `"BeOk.Api.Domain.User"`, ...) — это зашитые имена типов модели, не namespace; их смена потребовала бы миграцию переименования;
   - классы `BeOkDbContext`, `EnergyEvent`, `RecoveryPlan`, `User`, `RecoveryCheckIn` (имена классов остаются);
   - `DbContext` имя и имена таблиц (не меняются).
5. **Docker.** `compose.yaml`:
   - `beok` (frontend): build context `./src/energy/frontend`, dockerfile `Dockerfile` (лежит в той же папке). `COPY package.json package-lock.json ./` работает, т.к. контекст = папка фронта.
   - `api` (backend): build context `./src/energy/api`, dockerfile `Dockerfile`. Dockerfile правится: `COPY BeOk.Energy.Api.csproj ./`, `COPY . .`, `dotnet publish BeOk.Energy.Api.csproj ...`, `ENTRYPOINT ["dotnet", "BeOk.Energy.Api.dll"]`.
   - Имена сервисов compose (`beok`, `api`, `postgres`, `keycloak`, ...) не меняем (это может задеть внешние ссылки/ключ и порядок); меняются только пути сборки.
6. **CI** (`.github/workflows/ci.yml`): у `frontend`-джобы добавляется `working-directory: src/energy/frontend` для `npm ci/typecheck/build`; .NET-джобы по-прежнему в корне (slnx в корне), `docker compose config --quiet` без изменений.
7. **Корень остаётся** для общего: `BeOk.slnx`, `compose.yaml`, `.editorconfig`, `.gitattributes`, `.dockerignore`, `.github/`, `docs/`, `openspec/`, `observability/`, `keycloak/`, `README.md`, `AGENTS.md`. `BeOk.slnx` обновляется на новые пути проектов.
8. **`.editorconfig`** секция `[**/Migrations/*.cs]` — глоб-паттерн, после переезда продолжает работать без правок.
9. **`env.d.ts`** и `tsconfig.json`/`vite.config.ts` переезжают в `src/energy/frontend/`; `index.html` — туда же (Vite ищет его относительно root).
10. **`package.json` name** → `beok-energy-frontend` (по желанию, не ломает сборку; `package-lock.json` тоже правится синхронно).
11. **`.vscode/tasks.json`**: `node server.mjs` — из папки фронта (`--prefix`/cwd) или полный путь; `launch.json` webRoot → `${workspaceFolder}/src/energy/frontend/dist`.
12. **`tests/energy/frontend/`** — создать папку (пусто; при желании — короткий `README.md`, чтобы git её отслеживал).

## Risks / Trade-offs

- **Переименование namespace** — механическая замена `BeOk.Api` → `BeOk.Energy.Api` во всех `.cs` (и в `namespace` в миграциях), с исключением строк модели. Проверяем `dotnet build`/`dotnet test`.
- **`BeOk.slnx` пути** — обновить; иначе `dotnet build BeOk.slnx` не найдёт проекты.
- **CI/локальные команды** — `frontend` теперь не в корне: `npm`-команды запускаются в `src/energy/frontend/`; это описано в README.
- **EF-миграции** — после переименования namespace, `dotnet ef migrations add <name>` проверитрить на отсутствие лишней миграции (должна получиться пустой: модель не менялись). Если EF считает, что сущности переименованы — откатить/не менять строки модели.
- **Docker build context** — меняется на папки сервисов; проверить `compose config` и (по возможности) `docker compose build`.

## Compatibility

- Публичные API (`/api/...`), JWT/Keycloak, схема БД, имена таблиц — не меняются.
- Env-переменные (`BEOK_DB_*`, `AUTH_*`, `API_URL`, `VITE_*`) — не меняются.
- ViewModel/фронтовые пути — не меняются; меняются только пути в репозитории.
