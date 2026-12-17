# Design

## Context

Текущий локальный MVP: статический HTML/CSS/vanilla-JS frontend, Node.js-сервер [`server.mjs`](../../../server.mjs) со статикой и same-origin proxy `/api`, ASP.NET Core API и PostgreSQL. Первый серверный срез (`add-dotnet-energy-event-api`) перенёс на C# только CRUD журнала событий.

Оставшаяся доменная логика живёт в [`energy.mjs`](../../../energy.mjs):
- расчёты для отображения журнала (период, агрегация, quick wins, действия) — читают события с API; переносятся на сервер отдельным change `migrate-energy-insights-to-dotnet`;
- **восстановление и check-in** — `assessGoalScope`, `createRecoveryPlan`, `adaptPlanAfterCheckIn` (`clampLoad`) и storage-обёртки `loadRecoveryPlan`/`saveRecoveryPlan`/`loadCheckIns`/`saveCheckIns` — используют `localStorage` и не имеют серверного эквивалента.

Этот change переносит именно восстановление/check-in на сервер. Порядок миграции: `migrate-energy-insights-to-dotnet` (расчёты сводки/паттернов/действий) выполняется первым, после чего этот change переносит восстановление/check-in и удаляет `energy.mjs` целиком.

## Goals / Non-Goals

**Goals:**

- Хранить активный план восстановления (цель, приоритеты, практики, шкала нагрузки, дневная адаптация) в PostgreSQL через EF Core.
- Хранить историю ежедневных check-in в PostgreSQL.
- Перенести серверно значимую логику на C# 1:1 по поведению:
  - `assessGoalScope`: длина > 180 символов, ≥ 3 связок (`и|или|плюс|также`), широкие слова (`все`, `полностью`, `всегда`, `никогда`, `максимум`, `идеал`, `сразу`);
  - `createRecoveryPlan`: горизонт 3–21 день, непустые цель и критерий, дедупликация/тримминг приоритетов и практик, лимит по 3, `loadScore = priorities*2 + practices`; при overscoped — отказ с предложением сузить;
  - `adaptPlanAfterCheckIn`: если `overload` или `stress >= 4` или `energy <= 2`, то `targetLoad = max(3, baseline - 2)` и урезание `clampLoad` (сначала приоритеты до 1, затем практики до 1); `loadScore` не увеличивается.
- Подключить frontend к новым endpoints для загрузки активного плана, сохранения плана, check-in и истории check-in.
- Удалить остатки JS-доменного backend: `api.mjs` (клиентская обёртка переезжает в `app.js`); после этого change `energy.mjs` удаляется целиком (расчёты сводки/паттернов уже вынесены в `migrate-energy-insights-to-dotnet`); `server.mjs` — только статика и proxy; `energy.test.mjs` — удалить, покрытие переносится в C#.

**Non-Goals:**

- Не переносить на сервер расчёты, нужные для рендера журнала (`getPeriod`, `getPeriodEvents`, `aggregateByType`, `buildActions`, `quickWins`) — это делает отдельный change `migrate-energy-insights-to-dotnet`. Предполагается, что он выполнен до этого change.
- Не импортировать существующие `localStorage`-данные; серверная модель стартует пустой.
- Не добавлять аутентификацию, multi-user, изоляцию данных, внешнюю публикацию.
- Не вводить переключаемые версии API, микросервисы, очередь, кэш.
- Не менять UI/UX-копию и не добавлять новые продуктовые сценарии (модель оценки/health-signals живут в отдельных change).

## Decisions

1. **Модель данных.**
   - `RecoveryPlan`: `Id (Guid)`, `GoalText`, `HorizonDays`, `CriteriaText`, `CreatedAt` (UTC), `Priorities`/`Practices` (строки через EF owned collection в отдельных таблицах либо как упорядоченные списки), `LoadScore`, `IsActive`. Состояние всегда одно активное — последняя валидная запись; история смены плана в этом change не требуется.
   - `RecoveryCheckIn`: `Id (Guid)`, `RecoveryPlanId (FK)`, `Energy`, `Stress`, `Progress` (enum `on-track|partial|off-track`), `Overload`, `CreatedAt`.
   - `DailyAdjustment` — не отдельная таблица, а read-model ответа, вычисляемая из базового плана и самого свежего check-in (см. decision 4).
     - Альтернатива: хранить `DailyAdjustment` jsonb в плане. Отклонено: это дублирует вычисление и усложняет согласованность. При необходимости серверный `DailyAdjustment` кэшируется в ответе.
2. **Endpoints.** Под `/api/recovery-plan` и `/api/recovery-checkins`:
   - `GET /api/recovery-plan` — активный план + вычисленный `DailyAdjustment` (если есть check-in) или `204/404` если плана нет;
   - `POST /api/recovery-plan` — создать (заменить активный) план по `{ goalText, horizonDays, criteriaText, priorities[], practices[] }`, отказ 400 с problem+json при overscoped/неверных данных;
   - `POST /api/recovery-checkins` — check-in `{ energy, stress, progress, overload }`; API сохраняет check-in, привязывает к активному плану (400, если плана нет) и возвращает обновлённый `DailyAdjustment`;
   - `GET /api/recovery-checkins` — история check-in (desc).
3. **Слои и стиль.** Следовать существующей структуре: `Controllers/` + `Services/` (application services) + `Domain/` (enum'ы, валидация, чистые расчётные функции `GoalScopeAssessment`, `RecoveryPlanFactory`, `PlanLoadAdapter`) + `Data/` (EF) + `Contracts/Recovery/`. Расчётную логику держать в чистых статических функциях домена, покрытых unit-тестами независимо от БД.
4. **Адаптация плана.** `DailyAdjustment` вычисляется на сервере при `GET /api/recovery-plan` и `POST /api/recovery-checkins` из только что сохранённого плана и его свежего check-in, поэтому это детерминированная функция входа и не расходится с сохранённым состоянием. `GET` ответ возвращает `dailyAdjustment` только когда есть ≥1 check-in.
5. **Frontend.** `app.js` напрямую использует `fetch('/api/...')`, повторяя problem-details-разбор из `api.mjs` (общий хелпер `send` переезжает в `app.js`). При ошибке загрузки/сохранения UI явно показывает сообщение; успех — только после ответа API. Гостевое старшение/`localStorage` для плана/check-in не используется.
6. **Удаление JS backend.** Удалить `api.mjs` (источник данных и хелпер — в `app.js`), удалить `energy.mjs` целиком (к этому моменту расчёты из него уже вынесены в `migrate-energy-insights-to-dotnet`, а функции восстановления/check-in уходят на C#), удалить `energy.test.mjs`. `server.mjs` оставить с единственной ответственностью — статика и `/api` proxy; `Dockerfile` теряет стадию `node --test`.
7. **Тесты.** Перенести сценарии `energy.test.mjs`, соответствующие перенесённым операциям, в `tests/BeOk.Api.Tests`: unit-тесты домена (`GoalScope`, `RecoveryPlanFactory`, `PlanLoadAdapter`, `RecoveryCheckInValidation`) и интеграционные API-тесты через Testcontainers (create/get plan, check-in, история, overscoped-отказ, адаптация без увеличения нагрузки, persistence). Сохранить покрытие OpenSpec-сценариев `burnout-recovery-focus`.

## Risks / Trade-offs

- **Удаление JS-тестов снижает публичное покрытие Node-слоя.** Смягчение: покрытие переносится в C# на те же сценарии; `energy.mjs` удаляется, поэтому неперенесённые тесты потеряют субъекта, риск зафиксирован в tasks.
- **Потеря существующих `localStorage`-данных** пользователей прототипа. Смягчение: явно документируется отсутствие импорта; модель стартует пустой.
- **`buildActions`/`aggregateByType` уже перенесены** отдельным change `migrate-energy-insights-to-dotnet`; расчётные пороги и формулировки живут на сервере. В этом change не трогаем, чтобы ограничить blast radius.
- **Один активный план без истории версий.** Достаточно для MVP; при необходимости истории — отдельная таблица и change.
- **Возможное расхождение при адаптации**, если check-in сохранён, но план заменён. Смягчение: plan change атомарно инвалидирует/пересоздаёт связь, check-in привязан к `RecoveryPlanId`.

## Open Questions

- Нужен ли `dailyAdjustment` в отдельном хранимом поле для аудита или достаточно вычисляемого read-model? По умолчанию — вычисляемый (decision 4).
- Следует ли оставить `energy.mjs` с рендер-помощниками или удалить модуль целиком? Решено: удалить модуль целиком после переноса расчётов (`migrate-energy-insights-to-dotnet`) и восстановления/check-in (этот change), чтобы frontend был максимально простым.

## Compatibility

- Новые endpoints не затрагивают существующий контракт журнала (`/api/energy-events`) и `/health`.
- Форматы запросов/ответов восстановления переносят существующую клиентскую форму (`goal`, `priorities`, `practices`, `loadScore`, `dailyAdjustment`, check-in поля), чтобы UI менялся минимально.
- `Progress` хранится как enum, а в JSON отдаётся строкой `on-track`/`partial`/`off-track`.
