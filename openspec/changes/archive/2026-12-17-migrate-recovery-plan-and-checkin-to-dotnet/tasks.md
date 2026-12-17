# Tasks

## 1. Домен и контракты восстановления

- [x] 1.1 Определить enum `RecoveryProgress` (`on-track`, `partial`, `off-track`) с JSON-mapping на строки API по образцу `EnergyEventKindMapping`.
- [x] 1.2 Добавить чистые доменные функции: `GoalScopeAssessment.Assess(goal, criteria)` (порог 180 символов, ≥3 связок, широкие слова), `RecoveryPlanFactory.Create(...)` (горизонт 3–21, дедуп/трим/лимит по 3, `loadScore`), `PlanLoadAdapter.Adapt(plan, checkIn)` (`clampLoad`, target load, без увеличения нагрузки).
- [x] 1.3 Добавить доменную валидацию check-in (`energy`/`stress` 1–5, `progress` в допустимых значениях, `overload` bool) и валидацию запроса плана с теми же русскими сообщениями, что в текущем `energy.mjs`.
- [x] 1.4 Создать request/response DTO в `Contracts/Recovery/` (`CreateRecoveryPlanRequest`, `RecoveryPlanResponse`, `DailyAdjustmentResponse`, `CreateRecoveryCheckInRequest`, `RecoveryCheckInResponse`) с формой, совместимой с текущим клиентом.

## 2. Персистентность и сервисы

- [x] 2.1 Добавить entity `RecoveryPlan` и `RecoveryCheckIn` с XML-описаниями публичных свойств и EF-конфигурацией (owned/linked коллекции приоритетов и практик, FK, индексы по `CreatedAt`).
- [x] 2.2 Расширить `BeOkDbContext` (`DbSet`, `OnModelCreating`) и добавить EF Core migration для новых таблиц.
- [x] 2.3 Реализовать `IRecoveryPlanService`/`RecoveryPlanService`: получить активный план (+ вычисленный `DailyAdjustment`), создать/заменить активный план, пройти check-in, получить историю check-in.
- [x] 2.4 Зарегистрировать сервис в `ServiceCollectionExtensions`; убедиться, что существующие healthchecks и endpoints не затронуты.

## 3. HTTP-контроллеры

- [x] 3.1 `RecoveryPlanController`: `GET /api/recovery-plan` (200/204), `POST /api/recovery-plan` (201/400 problem+json при overscoped/невалидном).
- [x] 3.2 `RecoveryCheckInsController`: `POST /api/recovery-checkins` (201/400 — в т.ч. если активного плана нет), `GET /api/recovery-checkins` (200, desc).
- [x] 3.3 Проверить, что новые endpoints сохраняют loopback/CORS-границу и не ломают существующий JSON журнала.

## 4. Подключение интерфейса (тонкий клиент)

- [x] 4.1 Перенести `send`-хелпер и вызовы API в `app.js`; реализовать загрузку/сохранение плана, check-in и истории через новые endpoints.
- [x] 4.2 Убрать использование `localStorage` для плана и check-in; сохранить существующее отображение `goal`, `priorities`, `practices`, `loadScore`, `dailyAdjustment`.
- [x] 4.3 Показывать ошибки API и подтверждать успех только после ответа сервера (для плана и check-in), аналогично журналу.
- [x] 4.4 Обновить `index.html` только там, где нужны новые элементы состояния/статусов (без изменения продуктовой копии).

## 5. Удаление JS-доменного backend

- [x] 5.1 Удалить `energy.mjs` целиком (расчёты уже вынесены в `migrate-energy-insights-to-dotnet`, функции восстановления/check-in переехали на C#); убедиться, что `app.js` его не импортирует.
- [x] 5.2 Удалить `api.mjs` (клиентский слой уже в `app.js`).
- [x] 5.3 Удалить `energy.test.mjs` и стадию `node --test` из `Dockerfile`; `server.mjs` оставить только статикой и `/api` proxy.
- [x] 5.4 Проверить, что в репозитории не осталось доменных операций/хранилища плана и check-in на JavaScript.

## 6. Тесты

- [x] 6.1 Unit-тесты домена: `GoalScopeAssessment`, `RecoveryPlanFactory`, `PlanLoadAdapter`, валидация check-in/плана (FluentAssertions).
- [x] 6.2 Unit-тесты `RecoveryPlanService` на изолированном EF Core InMemory (создание/замена плана, check-in, история, отсутствие плана).
- [x] 6.3 Integration-тесты API через Testcontainers: create/get plan, overscoped → 400, check-in адаптирует план без увеличения нагрузки, история check-in, persistence между запросами.
- [x] 6.4 Убедиться, что покрытие перенесённых сценариев `burnout-recovery-focus` сохранено в C#-тестах.

## 7. Документация и проверка

- [x] 7.1 Обновить `README.md` и `docs/architecture-mvp.md`: план и check-in хранятся в PostgreSQL; `energy.mjs`/`api.mjs` удалены; `server.mjs` — статика и proxy.
- [x] 7.2 Запустить `dotnet test BeOk.slnx` (unit + integration) и `dotnet build`; фронтовые JS-тесты удалены вместе с `energy.test.mjs`.
- [x] 7.3 Проверить полный поток через Compose: создание плана, check-in и перезапуск API с сохранением данных в PostgreSQL.
