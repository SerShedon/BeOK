# Proposal

## Why

Проект живёт на GitHub, но не имеет автоматической проверки: `dotnet test`, `npm run build`, форматирование и валидность `compose.yaml` проверяются вручную. Для границы MVP нужен CI, который на каждый push/PR прогоняет сборку, тесты и проверку стиля, плюс автоматическое отслеживание обновлений зависимостей (Dependabot), чтобы не пропускать уязвимости. CD (сборка/публикация образов и деплой) сознательно отложен: хостинг пока не выбран.

## What Changes

- **GitHub Actions CI** (`.github/workflows/ci.yml`): на `push`/`pull_request` в `master` отдельные джобы — `frontend` (typecheck + build), `backend` (restore + build), `tests` (unit + интеграционные на Testcontainers), `validate` (`docker compose config --quiet` + `dotnet format --verify-no-changes`).
- **Dependabot** (`.github/dependabot.yml`): weekly-обновления для `nuget`, `npm`, `github-actions`, `docker`.
- **Единый стиль и line endings**: `.gitattributes` (`* text=auto eol=lf`), `.editorconfig` для миграций приведён к `end_of_line = lf`, один файл с CRLF нормализован, `dotnet format --verify-no-changes` проходит чисто.
- **Закрытие уязвимости NuGet**: `Microsoft.Bcl.Cryptography` поднят до патченной версии (устранён `NU1903`).

## Capabilities

### New Capabilities
- `ci-cd`: CI-проверки на GitHub Actions (frontend, backend, tests, validate) и автоматическое обновление зависимостей через Dependabot.

### Modified Capabilities
- (none)

## Impact

- `.github/workflows/ci.yml`, `.github/dependabot.yml` — новые файлы.
- `.gitattributes` — новый файл; `.editorconfig` — секция `[**/Migrations/*.cs]`.
- `src/BeOk.Api/BeOk.Api.csproj` — `Microsoft.Bcl.Cryptography` 10.0.16.
- `tests/BeOk.Api.Tests/AuthenticationApiTests.cs` — final newline.
- `README.md` — раздел про CI/Dependabot и локальную проверку `dotnet format`.
- `AGENTS.md` — упоминание CI.
