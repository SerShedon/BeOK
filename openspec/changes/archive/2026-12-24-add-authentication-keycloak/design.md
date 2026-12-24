# Design

## Context

Локальный MVP: Vue 3 SPA → `server.mjs` (статика + same-origin proxy `/api`) → ASP.NET Core API → PostgreSQL. Аутентификации нет; доменные данные общие для всех. Требуется вход пользователя (Keycloak), проверка владения записями, роль `user`, отдельная таблица пользователей в API, первичные ключи UUIDv7.

## Goals / Non-Goals

**Goals**

- OIDC-вход через Keycloak (SPA, public client + PKCE), Bearer-токен в API.
- Валидация JWT в ASP.NET Core, политика роли `user`.
- Провижн пользователя в таблицу `users` по `sub` из Keycloak; владение данными по внутреннему `Id`.
- UUIDv7 для всех PK.
- Отключаемая auth для тестов и локального запуска без Keycloak.

**Non-Goals**

- Отдельные сервисы идентичности, federated login (Google и т.п.), self-service регистрация, сброс пароля почтой.
- Несколько ролей/админ-панель (сейчас одна роль `user`; «нарежем» позже).
- Production hardening Keycloak (HA, внешняя БД, TLS) — только локальный стек.
- Клиентская телеметрия/аудит входа сверх стандартных логов Keycloak.

## Decisions

1. **Keycloak, `start-dev --import-realm`.** Для локального MVP — dev-режим с embedded H2 и импортом realm из файла `keycloak/realm/beok-realm.json`. Realm as code: клиент, роль, тестовый пользователь версионируются в git. Production — внешняя БД/TLS позже (не в этом change).

2. **SPA public client + PKCE.** Клиент `beok-frontend`: Standard Flow, PKCE S256, redirect URIs `http://127.0.0.1:4173/*` и `http://localhost:4173/*`, web origins те же. Без client secret (браузерный клиент). Direct access grants включаем только для локального удобства тестирования (получение токена через `curl`).

3. **Audience mapper.** В access token добавляем `aud=beok-api` (protocol mapper), API валидирует аудиторию.

4. **Роль из Keycloak → claim роли.** Realm-роли Keycloak приходят в `realm_access.roles`. На `OnTokenValidated` (или кастомный маппинг) переносим их в `ClaimTypes.Role`, чтобы `RequireRole("user")` работал. Политика `user` = требование роли `user`.

5. **Двойной адрес Keycloak (браузер vs контейнер).** Браузер ходит на `http://localhost:8080`, поэтому токены несут `iss=http://localhost:8080/realms/beok`. API в контейнере не резолвит `localhost`, поэтому:
   - `Authentication:Authority` = `http://localhost:8080/realms/beok` (ожидаемый issuer),
   - `Authentication:MetadataAddress` = `http://keycloak:8080/realms/beok/.well-known/openid-configuration` (внутренний, откуда реально тянутся ключи),
   - `ValidateIssuer` со `ValidIssuer = Authority`.
   Keycloak не «пинует» hostname (`KC_HOSTNAME_STRICT=false`), поэтому внутренняя метадата отдаёт рабочий `jwks_uri` (`keycloak:8080`). Локально (`dotnet run`) `MetadataAddress` не задаётся — используется `Authority`.

6. **Отдельная таблица `users` в API.** Поля: `Id` (UUIDv7, PK), `ExternalId` (Keycloak `sub`, unique), `Username` (`preferred_username`), `CreatedAt`. Провижн идемпотентен по `ExternalId`. Владение — по `Id`.

7. **Владение данными.** `OwnerId` (FK `users.Id`, cascade delete) в `energy_events`, `recovery_plans`, `recovery_checkins`. Все запросы фильтруются по `OwnerId`; создание проставляет `OwnerId`; удаление/чтение — только своих.

8. **UUIDv7.** `Guid.CreateVersion7()` при создании сущностей (event/plan/checkin/user). Схема БД не меняется (колонки и так `uuid`) — меняется только генерация значения.

9. **Отключаемость и тесты.** `Authentication:Enabled` (`false` в `appsettings.json`, `true` в `appsettings.Docker.json`). Схемы:
   - `Testing` → тестовая схема (`TestAuthHandler`), фиксированный пользователь, заголовки `X-Test-User`/`X-Test-Anonymous` для изоляции.
   - `Enabled=true` → JWT Bearer (Keycloak).
   - `Enabled=false` (локальный `dotnet run` без Keycloak) → dev-схема с фиксированным пользователем, чтобы API оставался работоспособным.

10. **Извлечение identity.** `UserProvisioningMiddleware` после `UseAuthentication`: берёт `sub`+`preferred_username`, вызывает `UserProvisioningService.EnsureUserAsync`, кладёт внутренний `Id` в scoped `ICurrentUserAccessor`. Сервисы читают `ICurrentUserAccessor.UserId`. `/health*` — `[AllowAnonymous]`.

## Risks / Trade-offs

- **Issuer/JWKS между браузером и контейнером** — главный источник ошибок; смягчение: `MetadataAddress` (внутренний) + `ValidIssuer` (внешний), проверяется живым входом.
- **UUIDv7 предсказуем по времени** — приемлемо: ID не в публичных URL, `CreatedAt` и так известен.
- **Миграции пересобраны** → требуется `docker compose down -v` (данные прототипа теряются) — согласовано.
- **Тяжесть Keycloak** для локального стека — приемлемо как проверка подхода; отключается флагом.
- **Тестовая/dev auth обходит реальную проверку** — строго не в `Docker`/production; документируется.

## Compatibility

- API-контракты (DTO) не меняются; меняются только требования авторизации (401 без токена).
- `dotnet test` работает через тестовую схему.
- `docker compose up --build -d` поднимает Keycloak; вход через `http://127.0.0.1:4173`.
