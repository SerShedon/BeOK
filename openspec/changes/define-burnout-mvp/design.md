# Design

## Context

Проект находится на стадии планирования: в репозитории пока нет прикладного кода, есть только OpenSpec-структура и новый change. См. `proposal.md` для мотивации и продуктовой рамки.

Нужно заложить архитектуру MVP, которая:
- покрывает тему выгорания end-to-end;
- остается безопасной в медицинских формулировках;
- масштабируется на следующий этап (общая модель «хорошего состояния»).

## Goals / Non-Goals

**Goals:**
- Определить модульную доменную модель из 5 capability-блоков с четкими границами ответственности.
- Спроектировать единый пользовательский поток: контекст -> самодиагностика -> энергобаланс -> план фокуса -> health guidance.
- Ввести safety-by-design правила для медицинских ограничений и эскалации по красным флагам.
- Подготовить архитектурный фундамент для расширения в wellness-платформу без полной переработки.

**Non-Goals:**
- Диагностика заболеваний, постановка клинического диагноза и назначение лечения.
- Разработка медицинского decision support уровня клиники.
- Детализация конкретного UI-кита, vendor-инфраструктуры и low-level API контрактов в текущем change.

## Decisions

1. **Capability-first decomposition**
   - Решение: строить MVP как набор из 5 capability (understanding, self-assessment, energy-balance, recovery-focus, health-signals), каждая с собственными требованиями.
   - Почему: снижает связность и позволяет итеративно выпускать части функционала.
   - Альтернативы:
     - Один монолитный capability «burnout-mvp» — отклонено, т.к. ухудшает управляемость и эволюцию.
     - Деление только по экранам UI — отклонено, т.к. требования теряют доменную устойчивость.

2. **Single longitudinal user profile**
   - Решение: все capability читают и обновляют единый профиль состояния пользователя (симптомы, стресс, энергия, цели, тренды).
   - Почему: нужен сквозной контекст для персонализации и динамики состояния.
   - Альтернативы:
     - Независимые профили по capability — отклонено, т.к. дублирует данные и ломает целостные рекомендации.

3. **Safety layer as cross-cutting policy**
   - Решение: внедрить общий слой контент-политик (non-diagnostic disclaimer, границы рекомендаций, red-flag escalation).
   - Почему: безопасность и доверие важнее агрессивной персонализации.
   - Альтернативы:
     - Локальные оговорки внутри отдельных модулей — отклонено, т.к. сложно поддерживать консистентность.

4. **Actionable micro-steps over heavy plans**
   - Решение: выдавать короткие рекомендации и планы (день/неделя), а не большие долгосрочные программы.
   - Почему: при выгорании высокая когнитивная перегрузка, требуется минимальный порог входа.
   - Альтернативы:
     - Длинные многоуровневые программы восстановления — отклонено для MVP как слишком тяжелые.

5. **Future-proof toward broader wellness state**
   - Решение: термины и структуры делать нейтральными и расширяемыми, чтобы позже добавить сон, питание, привычки и др. как новые capability.
   - Почему: соответствует продуктовой стратегии «в хорошем состоянии».
   - Альтернативы:
     - Жестко специализированная burnout-only модель — отклонено, т.к. усложнит стратегическое расширение.

## Risks / Trade-offs

- [Риск переинтерпретации как медсервис] -> Митигация: обязательные дисклеймеры, запрет на клинические утверждения, явная эскалация к специалистам.
- [Риск перегрузить пользователя вопросами] -> Митигация: адаптивные опросы и приоритизация ключевых сигналов в MVP.
- [Риск низкой достоверности саморепортов] -> Митигация: трендовый подход (динамика), а не разовая «оценка-вердикт».
- [Риск разрастания scope] -> Митигация: зафиксировать MVP-границы по 5 capability и откладывать смежные wellness-фичи в отдельные change.
- [Риск этической уязвимости рекомендаций] -> Митигация: policy-review контента и обязательная человеко-ориентированная формулировка без давления.

## Migration Plan

1. Утвердить текущий change как базовый доменный контракт по выгоранию.
2. В следующем change реализовать доменный слой данных и первичный сценарий онбординга/самодиагностики.
3. Добавить энерголог и weekly insights как второй инкремент.
4. Добавить recovery-focus план и ежедневный check-in как третий инкремент.
5. Добавить health-signals guidance + safety policy enforcement как четвертый инкремент.
6. После стабилизации подготовить отдельный change для расширения в общую wellness-модель.

## Verification Traceability (MVP)

Трассировка сценариев OpenSpec на автотесты ведется через именование тестов с префиксом
`[<capability>] <Requirement> / <Scenario>` в `energy.test.mjs`.

| Capability | Requirement | Scenario | Automated test |
|---|---|---|---|
| burnout-energy-balance | Energy Loss and Restorers Log | Log energy loss event | `[burnout-energy-balance] Energy Loss and Restorers Log / Log energy loss event` |
| burnout-energy-balance | Energy Loss and Restorers Log | Log energy restoring event | `[burnout-energy-balance] Energy Loss and Restorers Log / Log energy restoring event` |
| burnout-energy-balance | Weekly Energy Insights | Generate weekly insight report | `[burnout-energy-balance] Weekly Energy Insights / Generate weekly insight report` |
| burnout-energy-balance | Weekly Energy Insights | Highlight quick wins | `[burnout-energy-balance] Weekly Energy Insights / Highlight quick wins` |
| burnout-energy-balance | Action Prioritization | Build weekly prioritized actions | `[burnout-energy-balance] Action Prioritization / Build weekly prioritized actions` |
| burnout-recovery-focus | Recovery Goal Definition | Define short-horizon recovery goal | `[burnout-recovery-focus] Recovery Goal Definition / Define short-horizon recovery goal` |
| burnout-recovery-focus | Recovery Goal Definition | Prevent over-scoped goals | `[burnout-recovery-focus] Recovery Goal Definition / Prevent over-scoped goals` |
| burnout-recovery-focus | Focus Plan Builder | Build constrained focus plan | `[burnout-recovery-focus] Focus Plan Builder / Build constrained focus plan` |
| burnout-recovery-focus | Focus Plan Builder | Re-plan after disruption | `[burnout-recovery-focus] Focus Plan Builder / Re-plan after disruption` |
| burnout-recovery-focus | Daily Check-in for Recovery | Complete daily check-in | `[burnout-recovery-focus] Daily Check-in for Recovery / Complete daily check-in` |

Непривязанные тесты (валидация полей, storage и граничные условия) остаются
поддерживающими и дополняют проверку сценариев.

## Open Questions

- Какая целевая платформа для MVP в первой итерации: web, mobile или чат-интерфейс.
- Нужна ли в MVP локализация сразу на двух языках или достаточно русского.
- Требуется ли экспорт/шаринг отчета пользователя для передачи специалисту в первом релизе.
