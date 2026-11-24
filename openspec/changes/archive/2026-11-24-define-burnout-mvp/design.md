# Design

## Context

Проект находится на стадии MVP-концепта. Для упрощения фиксации результатов change `define-burnout-mvp` ограничен двумя capability: энергобаланс и recovery focus.

Нужно заложить реализацию MVP-среза, которая:
- покрывает цикл энергобаланса и ежедневного восстановления;
- остается безопасной в медицинских формулировках;
- позволяет независимо развивать остальные capability отдельными change.

## Goals / Non-Goals

**Goals:**
- Реализовать и верифицировать capability `burnout-energy-balance`.
- Реализовать и верифицировать capability `burnout-recovery-focus`.
- Упростить архивацию change за счет узкого проверяемого scope.

**Non-Goals:**
- Реализация capability `burnout-understanding` в этом change.
- Реализация capability `burnout-self-assessment` в этом change.
- Реализация capability `burnout-health-signals` в этом change.

## Decisions

1. **Change-level split by capability groups**
   - Решение: оставить в этом change только `energy-balance` и `recovery-focus`; остальные capability вынести в отдельные changes.
   - Почему: позволяет архивировать завершенный инкремент независимо от незавершенных потоков.
   - Альтернативы:
      - Один umbrella-change на все capability — отклонено, т.к. затрудняет фиксацию и архивацию по частям.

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

1. Заархивировать текущий change как завершенный инкремент `energy + recovery`.
2. Создать отдельный change для `understanding + self-assessment + data foundation`.
3. Создать отдельный change для `health-signals` и safety-guidance.
4. После стабилизации capability подготовить отдельный change для расширения в общую wellness-модель.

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
