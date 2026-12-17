# Tasks

## 1. Домен и контракты аналитики

- [x] 1.1 Вынести чистые доменные функции в `Domain/EnergyInsights/`: `PeriodWindow.For(reference)` (окно 7 дней, от начала UTC-дня минус 6 дней), фильтрация по окну.
- [x] 1.2 Реализовать `TypeAggregator.Aggregate(events, kind)` — группировка по `trim`+`ToLowerInvariant`, `count`, `averageImpact`, `averageEffort`, сортировка `count*averageImpact → count → averageImpact`.
- [x] 1.3 Реализовать quick wins (`averageImpact >= 4 && averageEffort <= 2`) и `EnergyActions.Build(drainers, restorers)` (до 3 действий), с приватными `EffectLabel`, `DifficultyLabel`, `PluralizeOccurrences`.
- [x] 1.4 Создать DTO в `Contracts/Insights/`: `EnergyInsightsResponse` (`period`, `summary`, `drainers`, `restorers`, `quickWins`, `actions`) и вложенные item-типы.

## 2. Сервис и контроллер

- [x] 2.1 Реализовать `IEnergyInsightsService`/`EnergyInsightsService`: загрузка событий окна из `BeOkDbContext` (фильтр по `CreatedAt` на уровне SQL) и сборка агрегированного ответа.
- [x] 2.2 Добавить `EnergyInsightsController` с `GET /api/energy-insights?reference=...`; невалидный `reference` → 400 problem+json.
- [x] 2.3 Зарегистрировать сервис в `ServiceCollectionExtensions`; не менять существующие endpoints и healthchecks.
- [x] 2.4 Проверить loopback/CORS-границу для нового endpoint.

## 3. Подключение интерфейса (тонкий клиент)

- [x] 3.1 Заменить клиентские расчёты в `app.js` на загрузку `GET /api/energy-insights` и рендер `summary`, `drainers`, `restorers`, `quickWins`, `actions`.
- [x] 3.2 Показывать ошибку API в блоках сводки/паттернов/действий, не вычисляя метрики локально.
- [x] 3.3 Убрать из `app.js` перенесённые пороги, формулировки и агрегацию.

## 4. Удаление JavaScript-расчётов

- [x] 4.1 Удалить `energy.mjs` целиком (расчёты перенесены на сервер); убедиться, что `app.js` не импортирует его.
- [x] 4.2 Убедиться, что в репозитории не осталось клиентских расчётов периода/паттернов/quick wins/действий на JavaScript.

## 5. Тесты

- [x] 5.1 Unit-тесты домена: `PeriodWindow`, `TypeAggregator` (регистронезависимая группировка, сортировка), quick wins, `EnergyActions`, плюрализация (FluentAssertions).
- [x] 5.2 Unit-тесты `EnergyInsightsService` на EF Core InMemory: пустой период → `averageImpact = null`, набор событий → ожидаемые сводки.
- [x] 5.3 Integration-тест endpoint через Testcontainers: набор событий → ожидаемые `drainers`, `restorers`, `quickWins`, `actions`.
- [x] 5.4 Убедиться, что покрытие сценариев `burnout-energy-balance` (weekly insight report, highlight quick wins, build weekly prioritized actions) сохранено в C#-тестах.

## 6. Документация и проверка

- [x] 6.1 Обновить `README.md` и `docs/architecture-mvp.md`: аналитика и действия считаются на сервере, frontend только рендерит.
- [x] 6.2 Запустить `dotnet build` и `dotnet test BeOk.slnx` (unit + integration).
- [x] 6.3 Проверить через Compose: сводка/паттерны/действия приходят с API и корректны при добавлении и удалении событий.
