const API_ENERGY_EVENTS = "/api/energy-events";
const API_ENERGY_INSIGHTS = "/api/energy-insights";
const API_RECOVERY_PLAN = "/api/recovery-plan";
const API_RECOVERY_CHECKINS = "/api/recovery-checkins";

const kindLabels = {
  drainer: "Потеря энергии",
  restorer: "Восстановитель",
};

const typeSuggestions = {
  drainer: [
    "Созвон без паузы",
    "Сложная задача",
    "Конфликт или напряженный разговор",
    "Перегрузка уведомлениями",
    "Дорога",
  ],
  restorer: [
    "Прогулка",
    "Пауза без экрана",
    "Разговор с близким",
    "Музыка",
    "Сон или тихий отдых",
  ],
};

const state = {
  kind: "drainer",
  events: [],
  insights: null,
  plan: null,
  checkIns: [],
};

const elements = {
  form: document.querySelector("#event-form"),
  type: document.querySelector("#event-type"),
  context: document.querySelector("#event-context"),
  impact: document.querySelector("#event-impact"),
  impactOutput: document.querySelector("#impact-output"),
  effort: document.querySelector("#event-effort"),
  effortOutput: document.querySelector("#effort-output"),
  effortField: document.querySelector("#effort-field"),
  submit: document.querySelector(".primary-button"),
  formNote: document.querySelector("#form-note"),
  formStatus: document.querySelector("#form-status"),
  datalist: document.querySelector("#event-types"),
  period: document.querySelector("#period-label"),
  drainerCount: document.querySelector("#drainer-count"),
  restorerCount: document.querySelector("#restorer-count"),
  averageImpact: document.querySelector("#average-impact"),
  journalCount: document.querySelector("#journal-count"),
  journalList: document.querySelector("#journal-list"),
  drainerInsights: document.querySelector("#drainer-insights"),
  restorerInsights: document.querySelector("#restorer-insights"),
  quickWins: document.querySelector("#quick-wins"),
  actions: document.querySelector("#actions-list"),
  recoveryForm: document.querySelector("#recovery-form"),
  goalText: document.querySelector("#goal-text"),
  goalHorizon: document.querySelector("#goal-horizon"),
  goalCriteria: document.querySelector("#goal-criteria"),
  focusPriorities: document.querySelector("#focus-priorities"),
  recoveryPractices: document.querySelector("#recovery-practices"),
  recoveryStatus: document.querySelector("#recovery-status"),
  scopeWarning: document.querySelector("#scope-warning"),
  recoveryPlan: document.querySelector("#recovery-plan"),
  checkInForm: document.querySelector("#checkin-form"),
  checkInEnergy: document.querySelector("#checkin-energy"),
  checkInEnergyOutput: document.querySelector("#checkin-energy-output"),
  checkInStress: document.querySelector("#checkin-stress"),
  checkInStressOutput: document.querySelector("#checkin-stress-output"),
  checkInProgress: document.querySelector("#checkin-progress"),
  checkInOverload: document.querySelector("#checkin-overload"),
  checkInStatus: document.querySelector("#checkin-status"),
  checkInCount: document.querySelector("#checkin-count"),
};

// ---------------------------------------------------------------------------
// API client
// ---------------------------------------------------------------------------

async function send(path, options = {}) {
  let response;
  try {
    response = await fetch(path, {
      ...options,
      headers: {
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...options.headers,
      },
    });
  } catch {
    throw new Error("Не удалось связаться с сервером. Проверьте, запущено ли приложение.");
  }

  if (response.status === 204) return null;

  if (!response.ok) {
    let message = `Сервер вернул ошибку ${response.status}.`;
    try {
      const problem = await response.json();
      const details = Object.values(problem.errors ?? {}).flat();
      message = details.join(" ") || problem.title || message;
    } catch {
      // Use the generic HTTP error when the response has no problem details.
    }
    throw new Error(message);
  }

  return response.json();
}

const loadEnergyEvents = () => send(API_ENERGY_EVENTS);

const createEnergyEvent = (event) =>
  send(API_ENERGY_EVENTS, {
    method: "POST",
    body: JSON.stringify({
      kind: event.kind,
      type: event.type,
      context: event.context,
      impact: event.impact,
      effort: event.effort,
    }),
  });

const deleteEnergyEvent = (id) =>
  send(`${API_ENERGY_EVENTS}/${encodeURIComponent(id)}`, { method: "DELETE" });

const loadInsights = () => send(API_ENERGY_INSIGHTS);

const loadRecoveryPlan = () => send(API_RECOVERY_PLAN);

const createRecoveryPlan = (payload) =>
  send(API_RECOVERY_PLAN, { method: "POST", body: JSON.stringify(payload) });

const loadCheckIns = () => send(API_RECOVERY_CHECKINS);

const createCheckIn = (payload) =>
  send(API_RECOVERY_CHECKINS, { method: "POST", body: JSON.stringify(payload) });

// ---------------------------------------------------------------------------
// Formatting helpers
// ---------------------------------------------------------------------------

function formatDate(date, options = {}) {
  return new Intl.DateTimeFormat("ru-RU", {
    day: "numeric",
    month: "short",
    ...options,
  }).format(date);
}

function formatPeriod(start, end) {
  const sameMonth = start.getMonth() === end.getMonth() && start.getFullYear() === end.getFullYear();
  if (sameMonth) {
    return `${start.getDate()}–${formatDate(end, { year: "numeric" })}`;
  }
  return `${formatDate(start)} – ${formatDate(end, { year: "numeric" })}`;
}

function formatNumber(value) {
  return new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 1 }).format(value);
}

function pluralizeRecords(count) {
  const mod10 = count % 10;
  const mod100 = count % 100;
  if (mod10 === 1 && mod100 !== 11) return "запись";
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 10 || mod100 >= 20)) return "записи";
  return "записей";
}

function pluralizeOccurrences(count) {
  const mod10 = count % 10;
  const mod100 = count % 100;
  if (mod10 === 1 && mod100 !== 11) return "раз";
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 10 || mod100 >= 20)) return "раза";
  return "раз";
}

function setText(element, value) {
  element.textContent = value;
}

function emptyState(message) {
  const wrapper = document.createElement("div");
  wrapper.className = "empty-state";
  const paragraph = document.createElement("p");
  paragraph.textContent = message;
  wrapper.append(paragraph);
  return wrapper;
}

function parseMultilineList(value) {
  return String(value || "")
    .split(/\r?\n/g)
    .map((item) => item.trim())
    .filter(Boolean);
}

// ---------------------------------------------------------------------------
// Rendering
// ---------------------------------------------------------------------------

function renderPeriodSummary() {
  const insights = state.insights;
  if (!insights) {
    setText(elements.period, "—");
    setText(elements.drainerCount, "0");
    setText(elements.restorerCount, "0");
    setText(elements.averageImpact, "—");
    return;
  }

  setText(elements.period, formatPeriod(new Date(insights.period.startAt), new Date(insights.period.endAt)));
  setText(elements.drainerCount, String(insights.summary.drainerCount));
  setText(elements.restorerCount, String(insights.summary.restorerCount));
  const average = insights.summary.averageImpact;
  setText(elements.averageImpact, average == null ? "—" : `${formatNumber(average)}/5`);
}

function renderJournal() {
  const sortedEvents = [...state.events].sort((first, second) => {
    return new Date(second.createdAt).getTime() - new Date(first.createdAt).getTime();
  });
  elements.journalList.replaceChildren();
  setText(elements.journalCount, `${state.events.length} ${pluralizeRecords(state.events.length)}`);

  if (sortedEvents.length === 0) {
    elements.journalList.append(emptyState("Здесь появятся события, которые вы будете замечать в течение недели."));
    return;
  }

  sortedEvents.slice(0, 12).forEach((event) => {
    const item = document.createElement("article");
    item.className = "journal-item";

    const main = document.createElement("div");
    main.className = "journal-main";
    const titleLine = document.createElement("div");
    titleLine.className = "journal-title-line";

    const title = document.createElement("span");
    title.className = "journal-title";
    title.textContent = event.type;
    title.title = event.type;

    const badge = document.createElement("span");
    badge.className = `kind-badge ${event.kind}`;
    badge.textContent = kindLabels[event.kind];
    titleLine.append(title, badge);

    const context = document.createElement("p");
    context.className = "journal-context";
    context.textContent = event.context;

    const meta = document.createElement("div");
    meta.className = "journal-meta";
    const date = new Date(event.createdAt);
    const dateMeta = document.createElement("span");
    dateMeta.textContent = Number.isNaN(date.getTime()) ? "Дата не указана" : formatDate(date, { hour: "2-digit", minute: "2-digit" });
    const impactMeta = document.createElement("span");
    impactMeta.textContent = `Влияние ${event.impact}/5`;
    meta.append(dateMeta, impactMeta);
    if (event.kind === "restorer" && Number.isFinite(Number(event.effort))) {
      const effortMeta = document.createElement("span");
      effortMeta.textContent = `Стоимость ${event.effort}/5`;
      meta.append(effortMeta);
    }

    main.append(titleLine, context, meta);
    const removeButton = document.createElement("button");
    removeButton.className = "delete-entry";
    removeButton.type = "button";
    removeButton.dataset.eventId = event.id;
    removeButton.textContent = "Удалить";
    removeButton.setAttribute("aria-label", `Удалить запись «${event.type}»`);
    item.append(main, removeButton);
    elements.journalList.append(item);
  });

  if (sortedEvents.length > 12) {
    const note = document.createElement("p");
    note.className = "form-note";
    note.textContent = `Показаны последние 12 записей из ${state.events.length}.`;
    elements.journalList.append(note);
  }
}

function renderMetricList(container, items, kind) {
  container.replaceChildren();
  if (items.length === 0) {
    container.append(emptyState(kind === "drainer" ? "Пока нет записей о потере энергии." : "Пока нет записей о восстановлении."));
    return;
  }

  items.slice(0, 4).forEach((item) => {
    const row = document.createElement("div");
    row.className = "metric-item";

    const name = document.createElement("span");
    name.className = "metric-name";
    name.textContent = item.type;
    name.title = item.type;
    const count = document.createElement("span");
    count.className = "metric-count";
    count.textContent = `${item.count} ${pluralizeOccurrences(item.count)}`;

    const bar = document.createElement("div");
    bar.className = "metric-bar";
    const barFill = document.createElement("span");
    barFill.style.width = `${Math.max(8, Math.min(100, (item.averageImpact / 5) * 100))}%`;
    bar.append(barFill);

    const detail = document.createElement("span");
    detail.className = "metric-detail";
    detail.textContent = `Среднее влияние: ${formatNumber(item.averageImpact)}/5`;
    if (kind === "restorer" && item.averageEffort > 0) {
      detail.textContent += ` · стоимость: ${formatNumber(item.averageEffort)}/5`;
    }

    row.append(name, count, bar, detail);
    container.append(row);
  });
}

function renderQuickWins(quickWins) {
  elements.quickWins.replaceChildren();
  if (!quickWins || quickWins.length === 0) {
    elements.quickWins.append(emptyState("Появится, когда восстановитель будет давать сильный эффект при небольшой стоимости повторения."));
    return;
  }

  quickWins.slice(0, 3).forEach((item) => {
    const row = document.createElement("div");
    row.className = "quick-win-item";
    const title = document.createElement("strong");
    title.textContent = `Повторять: ${item.type}`;
    title.title = title.textContent;
    const detail = document.createElement("span");
    detail.textContent = `эффект ${formatNumber(item.averageImpact)}/5 · стоимость ${formatNumber(item.averageEffort)}/5`;
    row.append(title, detail);
    elements.quickWins.append(row);
  });
}

function renderActions(actions) {
  elements.actions.replaceChildren();
  if (!actions || actions.length === 0) {
    elements.actions.append(emptyState("Сначала добавьте несколько событий. Здесь появится короткий список действий на ближайшую неделю."));
    return;
  }

  actions.forEach((action, index) => {
    const item = document.createElement("article");
    item.className = "action-item";
    const number = document.createElement("span");
    number.className = "action-number";
    number.textContent = String(index + 1).padStart(2, "0");

    const body = document.createElement("div");
    const title = document.createElement("div");
    title.className = "action-title";
    title.textContent = action.title;
    const detail = document.createElement("p");
    detail.className = "action-detail";
    detail.textContent = action.detail;
    body.append(title, detail);

    const tags = document.createElement("div");
    tags.className = "action-tags";
    const effect = document.createElement("span");
    effect.className = "action-tag effect";
    effect.textContent = action.effect;
    const difficulty = document.createElement("span");
    difficulty.className = "action-tag";
    difficulty.textContent = action.difficulty;
    tags.append(effect, difficulty);
    item.append(number, body, tags);
    elements.actions.append(item);
  });
}

function renderInsights() {
  const insights = state.insights;
  renderMetricList(elements.drainerInsights, insights?.drainers ?? [], "drainer");
  renderMetricList(elements.restorerInsights, insights?.restorers ?? [], "restorer");
  renderQuickWins(insights?.quickWins ?? []);
  renderActions(insights?.actions ?? []);
}

function renderRecoveryPlan() {
  elements.recoveryPlan.replaceChildren();
  const plan = state.plan;
  setText(elements.checkInCount, `${state.checkIns.length} ${pluralizeRecords(state.checkIns.length)}`);

  if (!plan) {
    elements.recoveryPlan.append(
      emptyState("Создайте короткую цель и ограниченный фокус-план. После этого ежедневный check-in сможет адаптировать день."),
    );
    return;
  }

  const wrapper = document.createElement("article");
  wrapper.className = "action-item";

  const number = document.createElement("span");
  number.className = "action-number";
  number.textContent = "GO";

  const body = document.createElement("div");
  const title = document.createElement("div");
  title.className = "action-title";
  title.textContent = plan.goal.text;

  const detail = document.createElement("p");
  detail.className = "action-detail";
  detail.textContent = `Горизонт: ${plan.goal.horizonDays} дн. · Критерий: ${plan.goal.criteria}`;

  const list = document.createElement("div");
  list.className = "journal-meta";
  const priority = document.createElement("span");
  priority.textContent = `Приоритеты: ${plan.priorities.join("; ")}`;
  const practices = document.createElement("span");
  practices.textContent = `Практики: ${plan.practices.join("; ")}`;
  list.append(priority, practices);

  if (plan.dailyAdjustment?.note) {
    const note = document.createElement("p");
    note.className = "form-note";
    note.textContent = plan.dailyAdjustment.note;
    body.append(title, detail, list, note);
  } else {
    body.append(title, detail, list);
  }

  const tags = document.createElement("div");
  tags.className = "action-tags";
  const load = document.createElement("span");
  load.className = "action-tag";
  load.textContent = `Нагрузка: ${plan.loadScore}`;
  tags.append(load);

  wrapper.append(number, body, tags);
  elements.recoveryPlan.append(wrapper);
}

function render() {
  renderPeriodSummary();
  renderJournal();
  renderInsights();
  renderRecoveryPlan();
}

// ---------------------------------------------------------------------------
// Form helpers
// ---------------------------------------------------------------------------

function updateFormForKind() {
  const isRestorer = state.kind === "restorer";
  document.querySelectorAll(".segment").forEach((segment) => {
    const isActive = segment.dataset.kind === state.kind;
    segment.classList.toggle("is-active", isActive);
    segment.setAttribute("aria-pressed", String(isActive));
  });
  elements.effortField.hidden = !isRestorer;
  elements.effort.disabled = !isRestorer;
  elements.submit.textContent = isRestorer ? "Сохранить восстановитель" : "Сохранить потерю энергии";
  elements.formNote.textContent = isRestorer
    ? "Стоимость помогает заметить восстановители, которые легко повторять."
    : "Интенсивность — это ваша субъективная оценка, а не диагноз.";
  elements.datalist.replaceChildren();
  typeSuggestions[state.kind].forEach((suggestion) => {
    const option = document.createElement("option");
    option.value = suggestion;
    elements.datalist.append(option);
  });
}

function updateRangeOutput(input, output) {
  setText(output, `${input.value} / 5`);
}

function showStatus(message) {
  setText(elements.formStatus, message);
  window.setTimeout(() => {
    if (elements.formStatus.textContent === message) setText(elements.formStatus, "");
  }, 3500);
}

function showRecoveryStatus(message) {
  setText(elements.recoveryStatus, message);
  window.setTimeout(() => {
    if (elements.recoveryStatus.textContent === message) setText(elements.recoveryStatus, "");
  }, 4000);
}

function showCheckInStatus(message) {
  setText(elements.checkInStatus, message);
  window.setTimeout(() => {
    if (elements.checkInStatus.textContent === message) setText(elements.checkInStatus, "");
  }, 4000);
}

function setFormBusy(isBusy) {
  elements.submit.disabled = isBusy;
  elements.type.disabled = isBusy;
  elements.context.disabled = isBusy;
  elements.impact.disabled = isBusy;
  elements.effort.disabled = isBusy || state.kind !== "restorer";
}

// ---------------------------------------------------------------------------
// Data loading
// ---------------------------------------------------------------------------

async function refreshEnergy() {
  try {
    const [events, insights] = await Promise.all([loadEnergyEvents(), loadInsights()]);
    state.events = events;
    state.insights = insights;
  } catch (error) {
    state.events = [];
    state.insights = null;
    showStatus(error?.message || "Не удалось загрузить журнал.");
  }
}

async function refreshRecovery() {
  try {
    const [plan, checkIns] = await Promise.all([loadRecoveryPlan(), loadCheckIns()]);
    state.plan = plan;
    state.checkIns = checkIns ?? [];
  } catch (error) {
    state.plan = null;
    state.checkIns = [];
    showRecoveryStatus(error?.message || "Не удалось загрузить план восстановления.");
  }
}

async function bootstrap() {
  await Promise.allSettled([refreshEnergy(), refreshRecovery()]);
  render();
}

// ---------------------------------------------------------------------------
// Event wiring
// ---------------------------------------------------------------------------

document.querySelectorAll(".segment").forEach((segment) => {
  segment.addEventListener("click", () => {
    state.kind = segment.dataset.kind;
    updateFormForKind();
  });
});

elements.impact.addEventListener("input", () => updateRangeOutput(elements.impact, elements.impactOutput));
elements.effort.addEventListener("input", () => updateRangeOutput(elements.effort, elements.effortOutput));

elements.form.addEventListener("submit", async (event) => {
  event.preventDefault();
  const formData = new FormData(elements.form);
  const type = String(formData.get("type") || "").trim();
  const context = String(formData.get("context") || "").trim();
  if (!type || !context) return;

  try {
    setFormBusy(true);
    await createEnergyEvent({
      kind: state.kind,
      type,
      context,
      impact: Number(formData.get("impact")),
      effort: state.kind === "restorer" ? Number(formData.get("effort")) : null,
    });
    await refreshEnergy();
    elements.form.reset();
    elements.impact.value = "3";
    elements.effort.value = "2";
    updateRangeOutput(elements.impact, elements.impactOutput);
    updateRangeOutput(elements.effort, elements.effortOutput);
    render();
    showStatus("Запись сохранена на сервере");
    elements.type.focus();
  } catch (error) {
    showStatus(error?.message || "Не удалось сохранить запись.");
  } finally {
    setFormBusy(false);
  }
});

elements.recoveryForm?.addEventListener("submit", async (event) => {
  event.preventDefault();
  setText(elements.scopeWarning, "");

  try {
    const plan = await createRecoveryPlan({
      goalText: elements.goalText.value,
      horizonDays: Number(elements.goalHorizon.value),
      criteriaText: elements.goalCriteria.value,
      priorities: parseMultilineList(elements.focusPriorities.value),
      practices: parseMultilineList(elements.recoveryPractices.value),
    });
    state.plan = plan;
    renderRecoveryPlan();
    showRecoveryStatus("Цель и фокус-план сохранены.");
  } catch (error) {
    const message = error?.message || "Не удалось сохранить план.";
    setText(elements.scopeWarning, message);
    showRecoveryStatus(message);
  }
});

elements.checkInForm?.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (!state.plan) {
    showCheckInStatus("Сначала сохраните цель восстановления и фокус-план.");
    return;
  }

  try {
    const submission = await createCheckIn({
      energy: Number(elements.checkInEnergy.value),
      stress: Number(elements.checkInStress.value),
      progress: elements.checkInProgress.value,
      overload: elements.checkInOverload.checked,
    });
    state.plan = submission.plan;
    state.checkIns = [submission.checkIn, ...state.checkIns];
    renderRecoveryPlan();
    showCheckInStatus("Check-in завершен. Дневной план адаптирован без увеличения нагрузки.");
  } catch (error) {
    showCheckInStatus(error?.message || "Не удалось сохранить check-in.");
  }
});

elements.journalList.addEventListener("click", async (event) => {
  const button = event.target.closest("[data-event-id]");
  if (!button) return;
  try {
    button.disabled = true;
    await deleteEnergyEvent(button.dataset.eventId);
    await refreshEnergy();
    render();
  } catch (error) {
    button.disabled = false;
    showStatus(error?.message || "Не удалось удалить запись.");
  }
});

updateRangeOutput(elements.impact, elements.impactOutput);
updateRangeOutput(elements.effort, elements.effortOutput);
if (elements.checkInEnergy && elements.checkInEnergyOutput) {
  updateRangeOutput(elements.checkInEnergy, elements.checkInEnergyOutput);
  elements.checkInEnergy.addEventListener("input", () => updateRangeOutput(elements.checkInEnergy, elements.checkInEnergyOutput));
}
if (elements.checkInStress && elements.checkInStressOutput) {
  updateRangeOutput(elements.checkInStress, elements.checkInStressOutput);
  elements.checkInStress.addEventListener("input", () => updateRangeOutput(elements.checkInStress, elements.checkInStressOutput));
}
updateFormForKind();
render();
bootstrap();
