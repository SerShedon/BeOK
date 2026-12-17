# Design

## Context

Журнал событий уже хранится в PostgreSQL и отдаётся `GET /api/energy-events`. Текущий frontend (`app.js`) считает недельную аналитику сам через `energy.mjs`:

- `getPeriod(reference)` → окно `[начало дня − 6 дней, конец дня]`;
- `getPeriodEvents` — фильтр событий по `createdAt` в этом окне;
- сводка: количество drainer/restorer и среднее влияние по периоду;
- `aggregateByType(events, kind)` — группировка по нормализованному типу (trim + `toLocaleLowerCase("ru-RU")`), `count`, `averageImpact`, `averageEffort`, сортировка по `count*averageImpact` → `count` → `averageImpact`;
- quick wins — `kind === "restorer" && averageImpact >= 4 && averageEffort <= 2`;
- `buildActions(drainerItems, restorerItems)` — до 3 действий с `effect`/`difficulty` и `pluralizeOccurrences`.

Цель этого change — убрать эти вычисления с клиента, чтобы frontend стал тонким.

## Goals / Non-Goals

**Goals:**

- Отдавать одним запросом всё, что нужно экранам «обзор», «quick wins» и «действия».
- Перенести расчёты 1:1 (те же пороги, порядок сортировки, формулировки `Высокий/Средний/Небольшой эффект`, `Низкая/Средняя/Высокая сложность`, плюрализация «раз/раза»).
- Оставлять расчёт детерминированным и тестируемым в изоляции от БД.

**Non-Goals:**

- Не переносить создание/удаление событий и click-логику — это уже API.
- Не вводить кэширование, материализованные представления, фоновые агрегаты.
- Не менять UI-копию и не добавлять новые продуктовые сценарии.
- Не добавлять аутентификацию/multi-user.

## Decisions

1. **Один read-only endpoint.** `GET /api/energy-insights?reference=<ISO-время>` (reference опционален, по умолчанию — `DateTimeOffset.UtcNow`).
   - Ответ: `period { startAt, endAt }`, `summary { drainerCount, restorerCount, averageImpact|null }`, `drainers[]`, `restorers[]`, `quickWins[]`, `actions[]`.
   - `reference` выбран явно, чтобы тесты и будущие периоды были детерминированы. Инвалидация reference в неверном ISO → 400.
2. **Слои и стиль.** Следовать существующей структуре: `Services/EnergyInsightsService` читает события из `BeOkDbContext`, чистые функции — в `Domain/EnergyInsights/*` (например `PeriodWindow`, `TypeAggregator`, `EnergyActions`), DTO — в `Contracts/Insights/`. Контроллер `Controllers/EnergyInsightsController`.
3. **Чтение событий.** Выборка ограничивается окном периода на уровне запроса EF Core (`CreatedAt >= start && CreatedAt < endExclusive`), затем в памяти группируются по типу. `reference` переводится в UTC, окно считается с усечением до начала (UTC) дня, чтобы совпадало с текущим клиентом для событий, хранимых в UTC.
4. **Нормализация типа.** `trim` + `ToLowerInvariant()` заменяет `toLocaleLowerCase("ru-RU")`; для отображаемого имени берётся первое встреченное `trim`-значение. Это эквивалентно для реалистичных ru-данных; риск зафиксирован ниже.
5. **Пороговые и текстовые функции** (`effectLabel`, `difficultyLabel`, `pluralizeOccurrences`) переносятся как приватные доменные функции с unit-тестами. UI их больше не содержит.
6. **Frontend.** `app.js` при загрузке делает `GET /api/energy-insights` и рендерит готовые массивы; `energy.mjs` удаляется полностью, кроме, при необходимости, `send`-хелпера, который уже в `app.js`. Недельная сводка/паттерны/quick wins/действия больше не вычисляются на клиенте.
7. **Тесты.** Unit-тесты чистых функций (окно периода, агрегация, сортировка, quick wins, действия, плюрализация) и integration-тест endpoint через Testcontainers (набор событий → ожидаемые сводки). Покрытие `energy.test.mjs` (weekly period, patterns ranking, quick wins, prioritized actions) переносится сюда.

## Risks / Trade-offs

- **`ToLowerInvariant` ≠ `toLocaleLowerCase("ru-RU")`** для экзотических строк и турецкой `I`; для русскоязычных данных совпадает. Смягчение: unit-тест на регистронезависимую группировку.
- **Расчёт на сервере при каждом запросе** — для локального MVP и малого объёма событий приемлемо. Смягчение: фильтрация окна на уровне SQL.
- **Формулировки на сервере** — их правки теперь требуют изменения C#. Принято ради тонкого клиента.
- **Удаление `energy.mjs`** — все ссылки и тесты надо перенести, иначе сборка/запуск ломается. Зафиксировано в tasks.

## Compatibility

- Существующий `/api/energy-events`, `/api/recovery-*` и `/health` не меняются.
- Формат полей ответа повторяет текущие клиентские объекты (`type`, `count`, `averageImpact`, `averageEffort`, `effect`, `difficulty`, `title`, `detail`), поэтому UI меняется минимально.
- `averageImpact` в сводке — `null`, когда в периоде нет событий (как сейчас UI показывает «—»).
