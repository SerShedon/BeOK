# Tasks

## 1. Стиль и line endings

- [x] 1.1 Добавить `.gitattributes` (`* text=auto eol=lf` + binary-исключения).
- [x] 1.2 Привести `[**/Migrations/*.cs]` в `.editorconfig` к `end_of_line = lf`; нормализовать файл без final newline; `dotnet format --verify-no-changes` проходит чисто.
- [x] 1.3 Поднять `Microsoft.Bcl.Cryptography` до 10.0.16 (устранить `NU1903`).

## 2. GitHub Actions CI

- [x] 2.1 `.github/workflows/ci.yml`: триггеры `push`/`pull_request` в `master`, `permissions: contents: read`, `concurrency`.
- [x] 2.2 Джобы `frontend` (npm ci, typecheck, build), `backend` (dotnet build BeOk.slnx), `tests` (dotnet test BeOk.slnx), `validate` (docker compose config --quiet + dotnet format --verify-no-changes).
- [x] 2.3 Кэши: NuGet cache (`actions/cache`, по `*.csproj`), `setup-node` cache npm.

## 3. Dependabot

- [x] 3.1 `.github/dependabot.yml`: nuget, npm, github-actions, docker — weekly.

## 4. Документация

- [x] 4.1 README: раздел про CI, Dependabot (включая как увидеть failed update), локальный `dotnet format`.
- [x] 4.2 AGENTS.md: упоминание CI workflow и Dependabot.

## 5. Проверка

- [x] 5.1 Локально: `dotnet build`, `dotnet test` (60), `dotnet format --verify-no-changes`, `npm run typecheck`, `npm run build`, `docker compose config --quiet`.
- [x] 5.2 После push: workflow зелёный на GitHub (джобы frontend/backend/tests/validate).
