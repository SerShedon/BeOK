# Tasks

## 1. Keycloak (realm as code)

- [x] 1.1 Добавить `keycloak/realm/beok-realm.json`: realm `beok`, роль `user`, SPA public client `beok-frontend` (PKCE, redirect/web origins на 4173), audience mapper `beok-api`, тестовый пользователь с ролью `user`.
- [x] 1.2 Добавить сервис `keycloak` в `compose.yaml` (`start-dev --import-realm`, монтаж realm JSON, порт `127.0.0.1:8080`).

## 2. Backend: модель и UUIDv7

- [x] 2.1 `Domain/User.cs` (`Id` UUIDv7, `ExternalId`, `Username`, `CreatedAt`).
- [x] 2.2 Добавить `OwnerId` в `EnergyEvent`, `RecoveryPlan`, `RecoveryCheckIn`.
- [x] 2.3 `BeOkDbContext`: `users`, `OwnerId` + FK/индексы; заменить `Guid.NewGuid()` на `Guid.CreateVersion7()` в сервисах.
- [x] 2.4 Пересобрать миграции под новую схему (данные можно потерять).

## 3. Backend: аутентификация и владение

- [x] 3.1 `Configuration/AuthenticationOptions.cs`.
- [x] 3.2 `Extensions/AuthenticationExtensions.cs`: JwtBearer (Authority/MetadataAddress/ValidIssuer/Audience), маппинг `realm_access.roles` → роли, политика `user`, тестовая/dev схемы.
- [x] 3.3 `Services/UserProvisioningService` (upsert по `ExternalId`), `ICurrentUserAccessor` + `CurrentUserAccessor`, `UserProvisioningMiddleware`.
- [x] 3.4 Подключить middleware/auth в `WebApplicationExtensions`/`ServiceCollectionExtensions`; `[Authorize(Policy="user")]` на доменных контроллерах, `[AllowAnonymous]` на health.
- [x] 3.5 Прокинуть `ICurrentUserAccessor` в сервисы, фильтрация/присвоение по владельцу.

## 4. Backend: конфигурация

- [x] 4.1 `appsettings.json` (`Authentication:Enabled=false`), `appsettings.Docker.json` (`true` + Authority/MetadataAddress/Audience), env в `compose.yaml` для `api`.

## 5. Frontend: OIDC-вход

- [x] 5.1 Добавить `keycloak-js`, инициализация (`src/auth/keycloak.ts`, конфиг с дефолтами).
- [x] 5.2 Bearer-токен в `src/api/client.ts` (refresh + заголовок), обработка 401.
- [x] 5.3 `main.ts`/`App.vue`: вход обязателен, показ пользователя и logout.

## 6. Тесты

- [x] 6.1 `TestAuthHandler` (Testing): фиксированный пользователь, `X-Test-User`/`X-Test-Anonymous`.
- [x] 6.2 Обновить фикстуры (`ResetAsync` → truncate `users`) и сервисные тесты (передавать `ICurrentUserAccessor`, `OwnerId`).
- [x] 6.3 Добавить тесты: 401 без токена, изоляция данных по владельцу.
- [x] 6.4 `dotnet build`/`dotnet test` — всё зелёное.

## 7. Проверка стека

- [x] 7.1 `docker compose up --build -d` — Keycloak/API/frontend healthy; вход через OIDC.
- [x] 7.2 Проверить реальный токен из Keycloak → API (curl) и изоляцию пользователей.

## 8. Документация

- [x] 8.1 `docs/adr/0002-authentication-keycloak.md`.
- [x] 8.2 Обновить `docs/architecture*.md`, `system-design.md`, `README.md`, `AGENTS.md`.
