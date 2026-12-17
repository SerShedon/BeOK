# Proposal

## Why

После переноса на сервер журнала (отдельный change) и недельной аналитики (`migrate-energy-insights-to-dotnet`) два законченных пользовательских сценария всё ещё работают только в браузере: цель/план восстановления и ежедневный check-in хранятся в `localStorage`, а их логика (`assessGoalScope`, `createRecoveryPlan`, `adaptPlanAfterCheckIn`, storage-обёртки) живёт в `energy.mjs`. Из-за этого:

- данные восстановления не сохраняются между устройствами и теряются при очистке браузера;
- серверный backend на C# не покрывает половину доменной модели MVP;
- целиком удалить "JavaScript backend" нельзя — `energy.mjs` продолжает нести доменные операции восстановления/адаптации плана.

Change завершает переход: переносит оставшиеся операции и их хранение на ASP.NET Core + PostgreSQL, после чего frontend остаётся тонким клиентом, а расчётный модуль `energy.mjs` больше не нужен.

## What Changes

- Добавить серверную доменную модель и API для цели/плана восстановления и ежедневных check-in с хранением в PostgreSQL через EF Core.
- Перенести серверно значимые операции из `energy.mjs` на C#: `assessGoalScope`, `createRecoveryPlan`, `adaptPlanAfterCheckIn` (с `clampLoad`), а также используемые ими ограничения (лимиты приоритетов/практик, шкала нагрузки, горизонт 3–21 день).
- Подключить текущий интерфейс к новым endpoints: создание/получение активного плана, прохождение check-in и загрузку истории check-in вместо `localStorage`.
- Убрать чтение/запись плана и check-in через браузерное хранилище; после миграции интерфейс строит эти экраны только по ответам API.
- Удалить `energy.mjs` целиком после миграции: функции восстановления/check-in и их storage-обёртки переносятся на C#, а расчёты сводки/паттернов уже вынесены в `migrate-energy-insights-to-dotnet`; клиентский слой вызовов переезжает в `app.js`.
- Пересобрать тесты: перенести сценарии восстановления/check-in на C# unit/integration-тесты (FluentAssertions, EF Core InMemory, Testcontainers), сохранив покрытие существующих OpenSpec-сценариев `burnout-recovery-focus`.
- **Удалить "JavaScript backend"**: убрать `api.mjs` (клиент уже перенесён в единый слой вызовов) и `energy.mjs` целиком (расчёты сводки/паттернов вынесены в `migrate-energy-insights-to-dotnet`, восстановление/check-in — в этом change), а `server.mjs` свести к чистой статике и same-origin proxy `/api`, без доменных операций и без `node:test`-тестов на перенесённую логику.

## Capabilities

### New Capabilities
- `recovery-plan-api`: серверная модель цели/плана восстановления, применение check-in, история check-in и адаптация плана без увеличения нагрузки.
- `frontend-thin-client`: интерфейс работает через API и не хранит план восстановления и check-in в браузере.

### Modified Capabilities
- `burnout-recovery-focus`: добавляется серверное хранение цели/плана и check-in; сценарии specify server behavior вместо localStorage.
- `local-development-runtime`: локальный runtime после изменений не содержит JS доменного backend; `energy.mjs` удалён, `server.mjs` — только статика и proxy.

## Impact

- Новые C# entities, EF Core migrations и endpoints; изменения `BeOkDbContext`, сервисов и контроллеров.
- Изменения `app.js`, `index.html` (статусы/ошибки API) и удаление `api.mjs`, `energy.mjs`, `energy.test.mjs` из репозитория.
- Обновление `Dockerfile` (тестовая стадия `node --test` удаляется), `README.md` и `docs/architecture-mvp.md` (обновление утверждения «план и check-in в localStorage»).
- Данные, уже сохранённые в `localStorage`, не импортируются; новая серверная модель начинается пустой (как и при первом срезе журнала).
- Границы безопасности те же: API только на loopback, без аутентификации и multi-user модели.
