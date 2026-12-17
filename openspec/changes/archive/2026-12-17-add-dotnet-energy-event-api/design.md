# Design

## Context

Текущий HTML/CSS/vanilla-JavaScript интерфейс использует `energy.mjs` для расчётов и хранит события, план восстановления и check-in в `localStorage`. Завершённые требования `burnout-energy-balance` определяют журнал, недельную сводку и приоритеты. Первый серверный срез переносит только CRUD журнала событий; расчёты и представление остаются в существующем frontend. Этот change объединяет три последовательных этапа: создание API, реструктуризацию и улучшение доменной модели.

## Goals / Non-Goals

**Goals:**

- Реализовать один ASP.NET Core API на C# и PostgreSQL как серверное хранилище событий энергобаланса.
- Поддержать чтение журнала, создание события потери/восстановления и удаление записи.
- Сделать вид события типобезопасным (`EnergyEventKind`) и компактным в хранении (`smallint`), сохранив HTTP-значения `drainer`/`restorer`.
- Разделить HTTP layer, application service, domain model, persistence и configuration; `Program.cs` — только композиция.
- Читать connection string и CORS origins из стандартной конфигурации ASP.NET Core.
- Обеспечить пустую базу при первом запуске и повторяемое локальное окружение Compose.
- Автоматически тестировать API и реальную интеграцию с PostgreSQL (`FluentAssertions`, Testcontainers).

**Non-Goals:**

- Переносить старые записи из `localStorage` или удалять/мигрировать старый ключ хранилища.
- Переносить цели восстановления, план и check-in на API.
- Добавлять регистрацию, аутентификацию, multi-user модель или разрешать внешний доступ к локальному API.
- Использовать PostgreSQL native `ENUM`, Vue, микросервисы, Redis, Kafka, Kubernetes или облачное развёртывание.

## Decisions

1. **Проекты и API.** Создать ASP.NET Core API с контроллерами и изолированные проекты API и тестов. Endpoints: `GET /api/energy-events`, `POST /api/energy-events`, `DELETE /api/energy-events/{id}`. `id` и `createdAt` (UTC) назначаются сервером; валидация возвращает предсказуемые HTTP-коды.
2. **Структура.** `Controllers/EnergyEventsController.cs` и `Controllers/HealthController.cs`; `Services/IEnergyEventService.cs` и `Services/EnergyEventService.cs`; DTO в `Contracts/EnergyEvents`; сущность в `Domain`; EF context в `Data`; CORS/environment в `Configuration`; регистрация зависимостей — `Extensions/ServiceCollectionExtensions.cs`; применение migrations — `Extensions/WebApplicationExtensions.cs`.
3. **Доменная модель.** `EnergyEventKind` имеет `Drainer = 1`, `Restorer = 2`; EF Core преобразует enum через `HasConversion<short>()` в `smallint`, check constraints используют `1`/`2` и связывают `Effort` с видом. Request DTO принимает строку API, domain entity хранит enum, response DTO снова отдаёт `drainer`/`restorer` через explicit mapping.
4. **Персистентность.** Хранить события через EF Core с PostgreSQL provider и версионируемыми EF migrations; запуск применяет ожидающие миграции. Не использовать `EnsureCreated`. Существующая строковая колонка `Kind` конвертируется миграцией через SQL `CASE`; неизвестное значение останавливает миграцию.
5. **Конфигурация.** `ConnectionStrings:BeOk` и `Cors:AllowedOrigins` читаются из `appsettings.*.json`, environment variables и их обычных overrides. Docker передаёт connection string через `ConnectionStrings__BeOk`. C#-код не содержит PostgreSQL host/port/username/password.
6. **Интеграция с frontend.** Статическая Node.js-служба проксирует same-origin путь `/api` в ASP.NET Core; интерфейс загружает/создаёт/удаляет события только после ответа сервера и показывает ошибки API, не переключаясь молча на `localStorage`.
7. **Compose.** PostgreSQL как внутренний Compose-сервис с именованным volume и health checks; API публикуется только на `127.0.0.1:5080`; обычный `docker compose down` сохраняет volume, явный сброс документируется отдельно.
8. **Тесты.** xUnit тестирует доменную валидацию на C#; `EnergyEventService` покрыт unit-тестами на изолированном EF Core InMemory; integration-тесты запускают PostgreSQL через Testcontainers и проверяют HTTP-сценарии и фактическую персистентность. Результаты проверяются `FluentAssertions`. Frontend `node --test energy.test.mjs` сохраняется.
9. **Стиль.** `.editorconfig` фиксирует: параметры/локальные переменные — `camelCase`, типы/члены — `PascalCase`, приватные поля — `_camelCase`, file-scoped namespaces.

## Risks / Trade-offs

- `smallint` вместо PostgreSQL enum выбран ради компактности и простоты миграций; numeric значения фиксированы.
- Для `dotnet test` с Testcontainers нужен доступный Docker Engine и образ PostgreSQL.
- Локальная база не изолирует записи по пользователям; API публикуется только на loopback и не безопасен для сетевого/production использования.
- При недоступности API журнал недоступен, тогда как цели и check-in остаются в `localStorage`; UI должен явно различать состояния.
- Volume PostgreSQL переживает `docker compose down`; сброс через удаление volume уничтожает локальные серверные записи.

## Compatibility

- `POST` принимает `kind: "drainer"` и `kind: "restorer"`; ответы продолжают содержать эти строки.
- `GET /api/energy-events` возвращает JSON array; `POST` — `201 Created` с серверными UUID/UTC и validation problem `400`; `DELETE` — `204` или `404`.
- `/health` и `/health/ready` сохраняют доступность для Compose health checks.
- Существующие rows `Kind` конвертируются во время миграции.
