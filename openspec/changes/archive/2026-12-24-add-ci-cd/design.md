# Design

## Context

Репозиторий: `https://github.com/SerShedon/BeOK` (публичный), ветка `master`. Стек: Vue 3 SPA (Vite, typecheck+build) → `dist/`; ASP.NET Core API (`net10.0`, решение `BeOk.slnx`); тесты: unit на InMemory + интеграционные API на Testcontainers (Docker в раннере). Локально Windows + `core.autocrlf=true`, `.editorconfig` требует `end_of_line = lf`.

## Goals / Non-Goals

**Goals**

- CI на каждый push/PR: `frontend`, `backend`, `tests`, `validate`.
- Проверка `dotnet format --verify-no-changes` и `docker compose config --quiet`.
- Единые LF line endings на всех ОС (в коммитах и рабочей копии).
- Dependabot (nuget/npm/github-actions/docker, weekly).
- Устранить `NU1903` по `Microsoft.Bcl.Cryptography`.

**Non-Goals**

- CD (сборка/публикация образов в GHCR, деплой) — отложено до выбора хостинга.
- GitHub Pages / деплой сайта — отдельно.
- CodeQL, code coverage, release-автоматизация.

## Decisions

1. **Один workflow `ci.yml`, 4 джобы.** `frontend`, `backend` — параллельно; `tests` и `validate` — независимо. `backend` собирает решение (`dotnet build BeOk.slnx`), `tests` отдельно гоняет `dotnet test BeOk.slnx` (интеграционные на Testcontainers). Это позволяет видеть отдельно «сборка» и «тесты».
2. **Кэши.** NuGet кэшируется через `actions/cache@v4` (`~/.nuget/packages`, ключ `hashFiles('**/*.csproj')`), потому что `setup-dotnet` с `cache: true` требует `packages.lock.json`, которого в проекте нет (первый прогон CI упал именно на этом). `actions/setup-node@v4` с `cache: npm` (package-lock).
3. **Docker на раннере.** `ubuntu-latest` уже имеет Docker — `Testcontainers` работает без доп. настройки. `docker compose config --quiet` доступен из `docker compose` на раннере.
4. **`dotnet format --verify-no-changes`.** Запускается в джобе `validate`; `--no-restore` не нужен, т.к. restore выполнит сам формат. В CI (Linux) рабочая копия всегда LF, но для локального Windows-прогона нужен `.gitattributes`, чтобы checkout давал LF.
5. **`.gitattributes`: `* text=auto eol=lf`.** В индексе git всё уже было LF (`git ls-files --eol`), но рабочая копия на Windows получала CRLF из-за `core.autocrlf=true` → `dotnet format` локально падал с `ENDOFLINE`. `eol=lf` в `.gitattributes` отменяет `autocrlf` и даёт LF в рабочей копии на Windows.
6. **`.editorconfig` для миграций: `end_of_line = lf`.** Раньше секция `[**/Migrations/*.cs]` требовала `crlf`, конфликтуя с `.gitattributes`. EF-миграции — обычный `.cs`; меняем на `lf`, BOM сохраняем (EF генерирует с BOM; `charset = utf-8-bom` оставлен). Один файл (`BeOkDbContextModelSnapshot.cs`/Designer) уже имел BOM в индексе.
7. **Уязвимость NuGet.** `Microsoft.Bcl.Cryptography` приходит транзитивно из `Npgsql`/`Npgsql.EntityFrameworkCore.PostgreSQL`. Патченная версия по GHSA — `10.0.16`. Добавляем прямой `PackageReference` 10.0.16 в `BeOk.Api.csproj` (переопределяет транзитивную), тесты получают его через ProjectReference.
8. **Dependabot.** Konfig `.github/dependabot.yml`: `nuget` (`/`), `npm` (`/`), `github-actions` (`/`), `docker` (`/`), `schedule: weekly`. Известное ограничение: если обновление невозможно, PR не создаётся; смотреть в Insights → Dependency graph → Dependabot. Это документируется в README.
9. **Concurrency.** `concurrency: { group: ci-${{ github.ref }}, cancel-in-progress: true }` — отменяет устаревшие прогоны на одном ref.
10. **Permissions.** `permissions: { contents: read }` на уровне workflow — минимальные права.
11. **Без секретов.** CI не использует Keycloak/секреты (тесты в окружении `Testing` с тестовой схемой auth).

## Risks / Trade-offs

- **Первый прогон может упасть** из-за невоспроизведённого окружения; после запуска на GitHub поправим (например, нюансы Testcontainers/лимитов Docker).
- **`dotnet format` ловит только `.editorconfig`-правила** — не заменяет code review.
- **Dependabot-шум** — при желании можно сузить до `github-actions`/`nuget`; сейчас включён весь набор.
- **Windows-разработчик:** после `.gitattributes` checkout даёт LF, `dotnet format` локально теперь проходит одинаково с CI.

## Compatibility

- Локальные команды (`dotnet test BeOk.slnx`, `npm run build`, `docker compose up`) не меняются.
- Workflow не требует секретов и готов к будущему добавлению CD (отдельный job/workflow на `master`).
