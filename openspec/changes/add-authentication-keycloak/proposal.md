# Proposal

## Why

Локальный MVP сейчас не имеет аутентификации и авторизации: любой клиент видит и меняет все данные, пользователь один «неявный», мультиарендность отсутствует. Для движения к production (и для базовой приватности wellbeing-данных, зафиксированной в `docs/system-design.md`) нужен вход пользователя, проверка владения каждой записью и роль. Также ID сущностей нужно перевести на UUIDv7 для лучшей локальности индексов при росте данных.

## What Changes

- Добавить **Keycloak** (OIDC/OAuth2) в локальный Docker Compose: realm `beok` как код (импорт JSON), SPA-клиент с PKCE, роль `user`, тестовый пользователь.
- Инструментировать **frontend**: вход/выход через OIDC (`keycloak-js`), Bearer-токен в запросах `/api`, отображение текущего пользователя.
- Инструментировать **ASP.NET Core API**: валидация JWT (`AddJwtBearer`), политика `user` (роль из Keycloak), защита всех доменных эндпоинтов, `/health*` — анонимны.
- Ввести **отдельную таблицу `users`** в API: `sub` из Keycloak → внутренний UUIDv7 `Id`, `username` (логин) — из `preferred_username`. Ключ владения — внутренний `Id`.
- Добавить **владение данными**: `OwnerId` (FK на `users`) в `energy_events`, `recovery_plans`, `recovery_checkins`; все запросы фильтруются/присваиваются по владельцу.
- Перевести **все первичные ключи на UUIDv7** (`Guid.CreateVersion7()`), миграции пересобрать (данные можно потерять — это прототип).
- Сделать auth **отключаемой конфигурацией** (`Authentication:Enabled`), чтобы тесты и локальный запуск без Keycloak работали.

## Capabilities

### New Capabilities
- `user-authentication`: вход через Keycloak (OIDC/PKCE), провижн пользователей из токена, роль `user`, владение данными, UUIDv7.

### Modified Capabilities
- `local-development-runtime`: Compose дополнительно поднимает Keycloak; API получает настройки аутентификации.

## Impact

- `compose.yaml` — сервис `keycloak`, env аутентификации для `api`, env для frontend (build-time defaults).
- Новый каталог `keycloak/realm/` (realm JSON как код).
- `src/BeOk.Api/BeOk.Api.csproj` — `Microsoft.AspNetCore.Authentication.JwtBearer`.
- `src/BeOk.Api/Domain/User.cs` (новый), `OwnerId` у доменных сущностей.
- `src/BeOk.Api/Data/BeOkDbContext.cs` — `users`, `OwnerId`, FK/индексы.
- `src/BeOk.Api/Data/Migrations/**` — пересобраны под новую схему.
- `src/BeOk.Api/Configuration/AuthenticationOptions.cs`, `Extensions/AuthenticationExtensions.cs`, `Extensions/UserProvisioningMiddleware.cs`, `Services/*` (фильтрация по владельцу), контроллеры (`[Authorize]`).
- Frontend: `keycloak-js`, `src/auth/*`, `src/api/client.ts`, `src/main.ts`, `src/App.vue`.
- Тесты: тестовая схема аутентификации, обновление фикстур/сервисных тестов, тесты изоляции владельцев.
- Docs: `docs/adr/0002-authentication-keycloak.md`, обновления `architecture*.md`, `system-design.md`, `README.md`, `AGENTS.md`.
