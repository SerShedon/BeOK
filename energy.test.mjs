import test from "node:test";
import assert from "node:assert/strict";
import {
  CHECKIN_LOG_KEY,
  RECOVERY_PLAN_KEY,
  STORAGE_KEY,
  aggregateByType,
  adaptPlanAfterCheckIn,
  assessGoalScope,
  buildActions,
  createRecoveryPlan,
  createEvent,
  getPeriodEvents,
  loadCheckIns,
  loadEvents,
  loadRecoveryPlan,
  saveCheckIns,
  saveEvents,
  saveRecoveryPlan,
} from "./energy.mjs";

function makeEvent(kind, type, impact, options = {}) {
  return {
    id: options.id ?? `${kind}-${type}-${Math.random()}`,
    kind,
    type,
    context: options.context ?? "Тестовый контекст",
    impact,
    effort: options.effort ?? (kind === "restorer" ? 2 : null),
    createdAt: options.createdAt ?? "2026-11-23T12:00:00.000Z",
  };
}

test("event creation keeps the required fields and validates input", () => {
  const event = createEvent({
    kind: "restorer",
    type: "  прогулка  ",
    context: "  после работы  ",
    impact: 5,
    effort: 1,
    now: new Date("2026-11-23T12:00:00.000Z"),
  });

  assert.equal(event.type, "прогулка");
  assert.equal(event.context, "после работы");
  assert.equal(event.impact, 5);
  assert.equal(event.effort, 1);
  assert.equal(event.createdAt, "2026-11-23T12:00:00.000Z");
  assert.throws(() => createEvent({ kind: "drainer", type: "", context: "контекст", impact: 2 }));
});

test("[burnout-energy-balance] Energy Loss and Restorers Log / Log energy loss event", () => {
  const event = createEvent({
    kind: "drainer",
    type: "Созвон без паузы",
    context: "Серия встреч подряд",
    impact: 4,
    now: new Date("2026-11-24T09:00:00.000Z"),
  });

  assert.equal(event.kind, "drainer");
  assert.equal(event.type, "Созвон без паузы");
  assert.equal(event.context, "Серия встреч подряд");
  assert.equal(event.impact, 4);
});

test("[burnout-energy-balance] Energy Loss and Restorers Log / Log energy restoring event", () => {
  const event = createEvent({
    kind: "restorer",
    type: "Прогулка",
    context: "После обеда",
    impact: 5,
    effort: 2,
  });

  assert.equal(event.kind, "restorer");
  assert.equal(event.effort, 2);
  assert.equal(event.context, "После обеда");
});

test("events can be saved and read from storage", () => {
  let stored = null;
  const storage = {
    getItem(key) {
      assert.equal(key, STORAGE_KEY);
      return stored;
    },
    setItem(key, value) {
      assert.equal(key, STORAGE_KEY);
      stored = value;
    },
  };
  const events = [makeEvent("drainer", "созвон", 4)];

  saveEvents(events, storage);
  assert.deepEqual(loadEvents(storage), events);
});

test("weekly period includes today and the previous six days only", () => {
  const reference = new Date(2026, 10, 23, 12, 0, 0);
  const events = [
    makeEvent("drainer", "сегодня", 3, { createdAt: new Date(2026, 10, 23, 11).toISOString() }),
    makeEvent("drainer", "неделю назад", 3, { createdAt: new Date(2026, 10, 17, 12).toISOString() }),
    makeEvent("drainer", "вне периода", 3, { createdAt: new Date(2026, 10, 16, 23, 59).toISOString() }),
  ];

  assert.deepEqual(
    getPeriodEvents(events, reference).map((event) => event.type),
    ["сегодня", "неделю назад"],
  );
});

test("patterns are ranked by frequency and average impact", () => {
  const events = [
    makeEvent("drainer", "Почта", 5),
    makeEvent("drainer", "почта", 4),
    makeEvent("drainer", "Сложная задача", 4),
  ];
  const [top, second] = aggregateByType(events, "drainer");

  assert.equal(top.count, 2);
  assert.equal(top.averageImpact, 4.5);
  assert.equal(second.type, "Сложная задача");
});

test("[burnout-energy-balance] Weekly Energy Insights / Generate weekly insight report", () => {
  const reference = new Date(2026, 10, 24, 12, 0, 0);
  const events = [
    makeEvent("drainer", "Почта", 5, { createdAt: new Date(2026, 10, 24, 9).toISOString() }),
    makeEvent("drainer", "Почта", 4, { createdAt: new Date(2026, 10, 23, 9).toISOString() }),
    makeEvent("restorer", "Прогулка", 4, { effort: 2, createdAt: new Date(2026, 10, 22, 9).toISOString() }),
  ];

  const periodEvents = getPeriodEvents(events, reference);
  const drainerTop = aggregateByType(periodEvents, "drainer")[0];
  const restorerTop = aggregateByType(periodEvents, "restorer")[0];

  assert.equal(drainerTop.type, "Почта");
  assert.equal(drainerTop.count, 2);
  assert.equal(drainerTop.averageImpact, 4.5);
  assert.equal(restorerTop.type, "Прогулка");
});

test("high-impact low-effort restorers become quick wins and prioritized actions", () => {
  const events = [
    makeEvent("restorer", "Прогулка", 5, { effort: 1 }),
    makeEvent("restorer", "Прогулка", 4, { effort: 2 }),
    makeEvent("drainer", "Совещания", 4),
  ];
  const restorers = aggregateByType(events, "restorer");
  const drainers = aggregateByType(events, "drainer");
  const actions = buildActions(drainers, restorers);

  assert.equal(restorers[0].averageImpact, 4.5);
  assert.equal(restorers[0].averageEffort, 1.5);
  assert.match(actions[0].title, /Прогулка/);
  assert.equal(actions[0].effect, "Высокий эффект");
  assert.equal(actions[0].difficulty, "Низкая сложность");
  assert.ok(actions.every((action) => action.effect && action.difficulty));
});

test("[burnout-energy-balance] Weekly Energy Insights / Highlight quick wins", () => {
  const restorers = aggregateByType(
    [
      makeEvent("restorer", "Прогулка", 5, { effort: 1 }),
      makeEvent("restorer", "Прогулка", 4, { effort: 2 }),
      makeEvent("restorer", "Музыка", 3, { effort: 3 }),
    ],
    "restorer",
  );
  const actions = buildActions([], restorers);

  assert.match(actions[0].title, /Прогулка/);
  assert.equal(actions[0].difficulty, "Низкая сложность");
  assert.equal(actions[0].effect, "Высокий эффект");
});

test("[burnout-energy-balance] Action Prioritization / Build weekly prioritized actions", () => {
  const drainers = aggregateByType(
    [
      makeEvent("drainer", "Совещания", 4),
      makeEvent("drainer", "Совещания", 5),
      makeEvent("drainer", "Почта", 3),
    ],
    "drainer",
  );
  const restorers = aggregateByType([makeEvent("restorer", "Прогулка", 4, { effort: 2 })], "restorer");
  const actions = buildActions(drainers, restorers);

  assert.ok(actions.length >= 1 && actions.length <= 3);
  assert.ok(actions.every((action) => action.effect && action.difficulty));
});

test("overscoped goals are detected and narrowed", () => {
  const scope = assessGoalScope(
    "Хочу полностью изменить все сразу и всегда быть в идеальной форме",
    "Делать много всего и также закрыть все зоны",
  );
  assert.equal(scope.isOverscoped, true);
  assert.ok(scope.reasons.length > 0);
  assert.match(scope.suggestion, /Сузьте цель/);
});

test("[burnout-recovery-focus] Recovery Goal Definition / Define short-horizon recovery goal", () => {
  const plan = createRecoveryPlan({
    goalText: "Снизить вечернее истощение",
    horizonDays: 7,
    criteriaText: "4 из 7 дней заканчиваю работу без перегруза",
    priorities: ["Одна ключевая задача"],
    practices: ["10 минут прогулки"],
    now: new Date("2026-11-24T08:00:00.000Z"),
  });

  assert.equal(plan.goal.text, "Снизить вечернее истощение");
  assert.equal(plan.goal.horizonDays, 7);
  assert.equal(plan.goal.criteria, "4 из 7 дней заканчиваю работу без перегруза");
});

test("[burnout-recovery-focus] Recovery Goal Definition / Prevent over-scoped goals", () => {
  assert.throws(
    () =>
      createRecoveryPlan({
        goalText: "Полностью изменить все аспекты жизни сразу и всегда держать идеальный режим",
        horizonDays: 7,
        criteriaText: "Сделать сразу много направлений",
        priorities: ["Одна ключевая задача"],
        practices: ["10 минут прогулки"],
      }),
    /Сузьте цель/,
  );
});

test("recovery plan keeps constrained priorities and practices", () => {
  const plan = createRecoveryPlan({
    goalText: "Снизить вечернее истощение",
    horizonDays: 7,
    criteriaText: "4 из 7 дней заканчиваю работу без перегруза",
    priorities: ["Буфер между встречами", "Одна ключевая задача", "Сократить поздние созвоны", "Лишний пункт"],
    practices: ["10 минут прогулки", "2 паузы без экрана", "Дыхание 3 минуты", "Лишняя практика"],
    now: new Date("2026-11-24T08:00:00.000Z"),
  });

  assert.equal(plan.goal.horizonDays, 7);
  assert.equal(plan.priorities.length, 3);
  assert.equal(plan.practices.length, 3);
  assert.equal(plan.loadScore, 9);
});

test("[burnout-recovery-focus] Focus Plan Builder / Build constrained focus plan", () => {
  const plan = createRecoveryPlan({
    goalText: "Стабилизировать ритм",
    horizonDays: 10,
    criteriaText: "5 из 7 рабочих дней с паузами",
    priorities: ["Фокус 1", "Фокус 2", "Фокус 3", "Фокус 4"],
    practices: ["Практика 1", "Практика 2", "Практика 3", "Практика 4"],
  });

  assert.deepEqual(plan.priorities, ["Фокус 1", "Фокус 2", "Фокус 3"]);
  assert.deepEqual(plan.practices, ["Практика 1", "Практика 2", "Практика 3"]);
});

test("daily check-in adapts plan without load increase", () => {
  const initial = createRecoveryPlan({
    goalText: "Сохранить ровный ритм в рабочие дни",
    horizonDays: 7,
    criteriaText: "5 дней из 7 без вечернего истощения",
    priorities: ["Одна ключевая задача", "Буфер между встречами", "Окно без уведомлений"],
    practices: ["Пауза в обед", "Короткая прогулка", "Дыхание"],
  });

  const adapted = adaptPlanAfterCheckIn(
    initial,
    {
      energy: 1,
      stress: 5,
      progress: "off-track",
      overload: true,
    },
    new Date("2026-11-24T18:00:00.000Z"),
  );

  assert.ok(adapted.loadScore <= initial.loadScore);
  assert.ok(adapted.priorities.length <= initial.priorities.length);
  assert.ok(adapted.practices.length <= initial.practices.length);
  assert.match(adapted.dailyAdjustment.note, /Нагрузка снижена/);
});

test("[burnout-recovery-focus] Focus Plan Builder / Re-plan after disruption", () => {
  const initial = createRecoveryPlan({
    goalText: "Снизить перегруз в будни",
    horizonDays: 7,
    criteriaText: "4 из 7 дней без срыва",
    priorities: ["Приоритет 1", "Приоритет 2", "Приоритет 3"],
    practices: ["Практика 1", "Практика 2", "Практика 3"],
  });

  const adapted = adaptPlanAfterCheckIn(initial, {
    energy: 2,
    stress: 5,
    progress: "off-track",
    overload: true,
  });

  assert.ok(adapted.loadScore <= initial.loadScore);
  assert.ok(adapted.priorities.length <= initial.priorities.length);
  assert.ok(adapted.practices.length <= initial.practices.length);
});

test("[burnout-recovery-focus] Daily Check-in for Recovery / Complete daily check-in", () => {
  const initial = createRecoveryPlan({
    goalText: "Сохранить управляемый день",
    horizonDays: 7,
    criteriaText: "5 дней с плановыми паузами",
    priorities: ["Приоритет 1", "Приоритет 2"],
    practices: ["Практика 1", "Практика 2"],
  });
  const checkIn = {
    energy: 3,
    stress: 3,
    progress: "on-track",
    overload: false,
  };

  const adapted = adaptPlanAfterCheckIn(initial, checkIn, new Date("2026-11-24T18:00:00.000Z"));

  assert.ok(adapted.dailyAdjustment.checkInAt);
  assert.equal(adapted.dailyAdjustment.energy, 3);
  assert.equal(adapted.dailyAdjustment.stress, 3);
  assert.equal(adapted.dailyAdjustment.progress, "on-track");
  assert.ok(adapted.loadScore <= initial.loadScore);
});

test("recovery plan and check-ins persist in storage", () => {
  const store = new Map();
  const storage = {
    getItem(key) {
      return store.has(key) ? store.get(key) : null;
    },
    setItem(key, value) {
      store.set(key, value);
    },
  };

  const plan = createRecoveryPlan({
    goalText: "Стабилизировать день",
    horizonDays: 7,
    criteriaText: "4 рабочих дня с паузами",
    priorities: ["Одна задача"],
    practices: ["Пауза 10 минут"],
  });
  saveRecoveryPlan(plan, storage);
  const checkIns = [{ id: "ci-1", energy: 3, stress: 3, progress: "on-track", overload: false }];
  saveCheckIns(checkIns, storage);

  assert.deepEqual(loadRecoveryPlan(storage), plan);
  assert.deepEqual(loadCheckIns(storage), checkIns);
  assert.ok(store.get(RECOVERY_PLAN_KEY));
  assert.ok(store.get(CHECKIN_LOG_KEY));
});
