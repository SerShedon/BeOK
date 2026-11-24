export const STORAGE_KEY = "beok-energy-events-v1";
export const RECOVERY_PLAN_KEY = "beok-recovery-plan-v1";
export const CHECKIN_LOG_KEY = "beok-recovery-checkins-v1";
export const WEEK_LENGTH = 7;

const DEFAULT_MAX_PRIORITIES = 3;
const DEFAULT_MAX_PRACTICES = 3;

export function loadEvents(storage = globalThis.localStorage) {
  try {
    const parsed = JSON.parse(storage.getItem(STORAGE_KEY) || "[]");
    if (!Array.isArray(parsed)) return [];

    return parsed.filter((event) => {
      return (
        event &&
        (event.kind === "drainer" || event.kind === "restorer") &&
        typeof event.type === "string" &&
        typeof event.context === "string" &&
        Number.isFinite(Number(event.impact)) &&
        typeof event.createdAt === "string"
      );
    });
  } catch {
    return [];
  }
}

export function saveEvents(events, storage = globalThis.localStorage) {
  storage.setItem(STORAGE_KEY, JSON.stringify(events));
}

export function loadRecoveryPlan(storage = globalThis.localStorage) {
  try {
    const parsed = JSON.parse(storage.getItem(RECOVERY_PLAN_KEY) || "null");
    if (!parsed || typeof parsed !== "object") return null;
    if (typeof parsed.goal !== "object" || !Array.isArray(parsed.priorities) || !Array.isArray(parsed.practices)) return null;
    return parsed;
  } catch {
    return null;
  }
}

export function saveRecoveryPlan(plan, storage = globalThis.localStorage) {
  storage.setItem(RECOVERY_PLAN_KEY, JSON.stringify(plan));
}

export function loadCheckIns(storage = globalThis.localStorage) {
  try {
    const parsed = JSON.parse(storage.getItem(CHECKIN_LOG_KEY) || "[]");
    return Array.isArray(parsed) ? parsed : [];
  } catch {
    return [];
  }
}

export function saveCheckIns(checkIns, storage = globalThis.localStorage) {
  storage.setItem(CHECKIN_LOG_KEY, JSON.stringify(checkIns));
}

export function createEvent({ kind, type, context, impact, effort, now = new Date() }) {
  if (kind !== "drainer" && kind !== "restorer") throw new TypeError("Unknown energy event kind");
  if (typeof type !== "string" || !type.trim()) throw new TypeError("Event type is required");
  if (typeof context !== "string" || !context.trim()) throw new TypeError("Event context is required");
  if (!Number.isInteger(Number(impact)) || Number(impact) < 1 || Number(impact) > 5) {
    throw new RangeError("Event impact must be between 1 and 5");
  }
  if (kind === "restorer" && (!Number.isInteger(Number(effort)) || Number(effort) < 1 || Number(effort) > 5)) {
    throw new RangeError("Restorer effort must be between 1 and 5");
  }

  return {
    id: globalThis.crypto?.randomUUID?.() ?? `${now.getTime()}-${Math.random().toString(16).slice(2)}`,
    kind,
    type: type.trim(),
    context: context.trim(),
    impact: Number(impact),
    effort: kind === "restorer" ? Number(effort) : null,
    createdAt: now.toISOString(),
  };
}

export function getPeriod(reference = new Date()) {
  const end = new Date(reference);
  const start = new Date(end);
  start.setHours(0, 0, 0, 0);
  start.setDate(start.getDate() - (WEEK_LENGTH - 1));
  return { start, end };
}

export function getPeriodEvents(events, reference = new Date()) {
  const { start, end } = getPeriod(reference);
  const endTime = end.getTime();
  return events.filter((event) => {
    const createdAt = new Date(event.createdAt).getTime();
    return Number.isFinite(createdAt) && createdAt >= start.getTime() && createdAt <= endTime;
  });
}

function average(values) {
  if (values.length === 0) return 0;
  return values.reduce((total, value) => total + value, 0) / values.length;
}

export function aggregateByType(events, kind) {
  const grouped = new Map();
  events
    .filter((event) => event.kind === kind)
    .forEach((event) => {
      const key = event.type.trim().toLocaleLowerCase("ru-RU");
      if (!grouped.has(key)) {
        grouped.set(key, {
          type: event.type.trim(),
          count: 0,
          impacts: [],
          efforts: [],
        });
      }
      const item = grouped.get(key);
      item.count += 1;
      item.impacts.push(Number(event.impact));
      if (kind === "restorer" && Number.isFinite(Number(event.effort))) {
        item.efforts.push(Number(event.effort));
      }
    });

  return [...grouped.values()]
    .map((item) => ({
      ...item,
      averageImpact: average(item.impacts),
      averageEffort: average(item.efforts),
    }))
    .sort((first, second) => {
      const firstScore = first.count * first.averageImpact;
      const secondScore = second.count * second.averageImpact;
      return secondScore - firstScore || second.count - first.count || second.averageImpact - first.averageImpact;
    });
}

function effectLabel(averageImpact) {
  if (averageImpact >= 4) return "Высокий эффект";
  if (averageImpact >= 3) return "Средний эффект";
  return "Небольшой эффект";
}

function difficultyLabel(value) {
  if (value <= 2) return "Низкая сложность";
  if (value <= 3.5) return "Средняя сложность";
  return "Высокая сложность";
}

function pluralizeOccurrences(count) {
  const mod10 = count % 10;
  const mod100 = count % 100;
  if (mod10 === 1 && mod100 !== 11) return "раз";
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 10 || mod100 >= 20)) return "раза";
  return "раз";
}

function normalizeList(raw) {
  return [...new Set(raw.map((item) => String(item || "").trim()).filter(Boolean))];
}

export function assessGoalScope(goalText, criteriaText = "") {
  const text = `${String(goalText || "").trim()} ${String(criteriaText || "").trim()}`.trim();
  const reasons = [];
  const lower = text.toLocaleLowerCase("ru-RU");
  const splitters = (lower.match(/\b(и|или|плюс|также)\b/g) || []).length;
  const broadWords = ["все", "полностью", "всегда", "никогда", "максимум", "идеал", "сразу"];

  if (text.length > 180) reasons.push("Формулировка слишком длинная для короткого цикла.");
  if (splitters >= 3) reasons.push("В цели слишком много направлений одновременно.");
  if (broadWords.some((word) => lower.includes(word))) reasons.push("Есть слишком широкие или абсолютные формулировки.");

  const isOverscoped = reasons.length > 0;
  const suggestion = isOverscoped
    ? "Сузьте цель до одного результата на 7-14 дней и добавьте 1-2 измеримых критерия прогресса."
    : "";

  return { isOverscoped, reasons, suggestion };
}

export function createRecoveryPlan({
  goalText,
  horizonDays,
  criteriaText,
  priorities,
  practices,
  now = new Date(),
}) {
  const goal = String(goalText || "").trim();
  const criteria = String(criteriaText || "").trim();
  const parsedHorizon = Number(horizonDays);
  if (!goal) throw new TypeError("Recovery goal is required");
  if (!criteria) throw new TypeError("Recovery criteria are required");
  if (!Number.isInteger(parsedHorizon) || parsedHorizon < 3 || parsedHorizon > 21) {
    throw new RangeError("Recovery horizon must be between 3 and 21 days");
  }

  const scope = assessGoalScope(goal, criteria);
  if (scope.isOverscoped) {
    throw new RangeError(scope.suggestion);
  }

  const normalizedPriorities = normalizeList(priorities).slice(0, DEFAULT_MAX_PRIORITIES);
  const normalizedPractices = normalizeList(practices).slice(0, DEFAULT_MAX_PRACTICES);
  if (normalizedPriorities.length === 0) throw new TypeError("At least one priority is required");
  if (normalizedPractices.length === 0) throw new TypeError("At least one practice is required");

  return {
    goal: {
      text: goal,
      horizonDays: parsedHorizon,
      criteria,
      createdAt: now.toISOString(),
    },
    priorities: normalizedPriorities,
    practices: normalizedPractices,
    loadScore: normalizedPriorities.length * 2 + normalizedPractices.length,
  };
}

function clampLoad(plan, maxLoad) {
  const priorities = [...plan.priorities];
  const practices = [...plan.practices];
  while (priorities.length * 2 + practices.length > maxLoad) {
    if (priorities.length > 1) {
      priorities.pop();
      continue;
    }
    if (practices.length > 1) {
      practices.pop();
      continue;
    }
    break;
  }
  return { priorities, practices };
}

export function adaptPlanAfterCheckIn(plan, checkIn, now = new Date()) {
  const baselineLoad = Number(plan.loadScore) || plan.priorities.length * 2 + plan.practices.length;
  const energy = Number(checkIn.energy);
  const stress = Number(checkIn.stress);
  const overload = Boolean(checkIn.overload);

  let targetLoad = baselineLoad;
  let note = "План оставлен без увеличения нагрузки.";

  if (overload || stress >= 4 || energy <= 2) {
    targetLoad = Math.max(3, baselineLoad - 2);
    note = "Нагрузка снижена: оставлен упрощенный вариант на день.";
  }

  const reduced = clampLoad(plan, targetLoad);
  const adjustedLoad = reduced.priorities.length * 2 + reduced.practices.length;

  return {
    ...plan,
    priorities: reduced.priorities,
    practices: reduced.practices,
    loadScore: Math.min(adjustedLoad, baselineLoad),
    dailyAdjustment: {
      note,
      checkInAt: now.toISOString(),
      energy,
      stress,
      progress: checkIn.progress,
      overload,
      baselineLoad,
    },
  };
}

export function buildActions(drainerItems, restorerItems) {
  const actions = [];
  const quickWin = restorerItems.find((item) => item.averageImpact >= 4 && item.averageEffort <= 2);
  if (quickWin) {
    actions.push({
      title: `Запланировать «${quickWin.type}» дважды на следующую неделю`,
      detail: "Начните с уже проверенного восстановления, не добавляя новую привычку.",
      effect: effectLabel(quickWin.averageImpact),
      difficulty: "Низкая сложность",
    });
  }

  drainerItems.slice(0, 2).forEach((item) => {
    actions.push({
      title: `Сделать одну границу для «${item.type}»`,
      detail: `Это повторялось ${item.count} ${pluralizeOccurrences(item.count)}; выберите один момент, где можно сократить воздействие.`,
      effect: effectLabel(item.averageImpact),
      difficulty: difficultyLabel(item.count >= 4 ? 3.5 : 2),
    });
  });

  restorerItems
    .filter((item) => !quickWin || item.type !== quickWin.type)
    .slice(0, 2)
    .forEach((item) => {
      if (actions.length >= 3) return;
      actions.push({
        title: `Оставить место для «${item.type}»`,
        detail: "Повторите знакомый способ восстановления в удобный момент, без обязательства делать его идеально.",
        effect: effectLabel(item.averageImpact),
        difficulty: difficultyLabel(item.averageEffort || 2),
      });
    });

  return actions.slice(0, 3);
}
