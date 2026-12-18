# frontend-thin-client Specification

## MODIFIED Requirements

### Requirement: Отсутствие JavaScript-доменного backend
Frontend в виде Vue 3 SPA ДОЛЖЕН не содержать доменных операций и расчётов энергобаланса, восстановления, check-in и аналитики; серверная логика реализуется на ASP.NET Core, а Vue-компоненты и Pinia-сторы только вызывают API и рендерят ответы.

#### Scenario: Журнал и аналитика только через API
- **WHEN** интерфейс строит журнал, сводку, паттерны, quick wins и действия
- **THEN** Vue-сторы получают события из `/api/energy-events` и аналитику из `/api/energy-insights` и компоненты только рендерят их, без клиентских расчётов периода, агрегации или порогов

#### Scenario: План и check-in только через API
- **WHEN** пользователь сохраняет план восстановления или проходит check-in
- **THEN** действия Pinia-стора вызывают `/api/recovery-plan` и `/api/recovery-checkins` и компоненты отображают ответ, не вычисляя шкалу нагрузки и дневную адаптацию локально

#### Scenario: Удаление перенесённых модулей
- **WHEN** разработчик проверяет репозиторий после миграции на Vue
- **THEN** `app.js`, `energy.mjs`, `api.mjs` и `energy.test.mjs` отсутствуют, точка входа — `src/main.ts`, а `server.mjs` содержит только раздачу `dist/` и proxy `/api`
