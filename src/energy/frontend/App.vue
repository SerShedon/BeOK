<template>
  <aside v-if="demo" class="demo">
    <label>Демо · временные данные
      <select :value="profile" @change="switchProfile">
        <option value="empty">Новый пользователь</option>
        <option value="unlocked">Все разделы · без записей</option>
        <option value="start">Первые три дня</option>
        <option value="month">Месяц</option>
        <option value="busy">Высокая нагрузка</option>
        <option value="recovery">Восстановление</option>
        <option value="edge">Длинные записи и пропуски</option>
      </select>
    </label>
  </aside>
  <RpgNav :pages="available" :active="active" @select="navigate" />
  <main>
    <div class="row title">
      <h1>{{ headings[active] }}</h1>
      <small v-if="!journalDay">{{ active === 'Аналитика' ? period : formatDate(today, { weekday: "short", month: "long" }) }}</small>
    </div>
    <p v-if="authError" role="alert">{{ authError }}</p>
    <p v-if="canDiary && energy.error && active !== 'План' && active !== 'Опросы'" role="alert">
      {{ energy.error }} <button @click="energy.refreshEnergy()">Повторить загрузку</button>
    </p>
    <p v-if="canPlan && recovery.error && (isToday || active === 'План')" role="alert">
      {{ recovery.error }} <button @click="reloadPlan">Повторить загрузку</button>
    </p>
    <p role="status" class="notice">{{ notice }}</p>

    <DailyView v-show="isToday" :visible="isToday" :today="today" />
    <section v-if="canPlan && isToday && !loading && !recovery.error" class="camp">
      <div>
        <small>План восстановления</small>
        <h2>{{ recovery.plan?.goal.text ?? "Нужен план на ближайшие дни?" }}</h2>
        <p v-if="!recovery.plan">Выберите цель и несколько шагов. Их можно менять в любой момент.</p>
        <p v-else-if="canLoad && latest">Энергия {{ latest.energy }}/5 · Стресс {{ latest.stress }}/5{{ latest.suggestSimplification && recovery.plan.loadScore === latest.baselineLoad ? " · Можно сократить список дел" : "" }}</p>
        <p v-else-if="canLoad">Отметьте стресс и нагрузку, чтобы выбрать посильные шаги.</p>
      </div>
      <div>
        <button v-if="!recovery.plan" class="primary-button" @click="open('plan')">Создать план</button>
        <template v-else>
          <button class="link" @click="navigate('План')">К шагам плана →</button>
          <button v-if="canLoad && !latest" class="link" @click="open('check')">Оценить нагрузку</button>
        </template>
      </div>
    </section>
    <template v-if="canDiary && isToday || active === 'Дневник'">
      <div class="row journal-heading">
        <h2>{{ isToday ? "События дня" : journalDay ? "События за день" : "Все события" }}</h2>
        <button class="link" @click="open('event')">＋ Добавить событие</button>
      </div>
      <p v-if="loadingEnergy" role="status">Загружаем записи…</p>
      <JournalList v-else-if="!energy.error || energy.events.length" :key="active" v-model:factor-ids="factorIds" v-model:local-day="journalDay" @repeat="open('event', $event)" @edit="open('edit', $event)" :today="isToday ? today : undefined" />
      <button v-if="isToday" class="link more" @click="navigate('Дневник')">Открыть дневник →</button>
    </template>
    <template v-else-if="active === 'Аналитика'">
      <StateTrends v-if="daily.data?.day" :data="daily.data" />
      <DailyHistory v-if="daily.data" :history="daily.data.history" />
      <p v-if="loadingEnergy" role="status">Загружаем обзор…</p>
      <template v-else-if="energy.insights">
        <template v-if="energy.insights.summary.drainerCount || energy.insights.summary.restorerCount">
          <InsightsSection @factor="navigate('Дневник', '', true, $event)" :insights="energy.insights" @day="navigate('Дневник', $event)" />
        </template>
        <section v-else-if="!energy.error" class="adjustment">
          <h2>За эти семь дней записей пока нет</h2>
          <p>Добавьте событие, чтобы увидеть, что забирает силы и что помогает их вернуть.</p>
          <button class="link" @click="open('event')">＋ Добавить событие</button>
        </section>
        <WeekComparison v-if="energy.insights.comparison" :insights="energy.insights" />
      </template>
      <EffectWeek v-if="daily.data?.effectWeek?.length" :days="daily.data.effectWeek" />
    </template>
    <AssessmentView v-else-if="active === 'Опросы'" :show-map="level>=10" :show-bat="level>=14 || !!savedSections?.bat" />
    <template v-else-if="active === 'План' && !loading && !recovery.error">
      <RecoveryPlanCard :can-load="canLoad" :plan="recovery.plan" :check-ins-count="recovery.checkIns.length" />
      <div class="row controls">
        <button v-if="canLoad && recovery.plan" class="primary-button" @click="open('check')">Отметить состояние</button>
        <button :class="recovery.plan ? 'link' : 'primary-button'" @click="open('plan')">
          {{ recovery.plan ? 'Заменить план' : 'Создать план' }}
        </button>
        <button v-if="recovery.plan" class="link" @click="open('editPlan', undefined, recovery.plan)">Изменить план</button>
        <button v-if="recovery.plan" class="link" @click="open('finish')">Завершить план</button>
      </div>
      <RecoveryHistory v-if="recovery.plan && (canLoad || recovery.checkIns.length)" :entries="recovery.checkIns" />
      <PlanArchive :key="recovery.plan?.id ?? 'none'" @resume="resume" />
    </template>
  </main>
  <footer>BeOK помогает наблюдать за самочувствием и не заменяет медицинскую диагностику.</footer>

  <dialog ref="dialog" aria-labelledby="form-title" @close="form = null">
    <div class="row">
      <h2 id="form-title">{{ form ? (form === 'event' && sourceEvent ? 'Повторить событие' : titles[form]) : '' }}</h2>
      <button aria-label="Закрыть" class="close" @click="dialog?.close()">×</button>
    </div>
    <p v-if="form === 'event' && (sourceEvent || journalDay)">Новая запись получит текущее время.</p>
    <template v-if="form === 'edit' && sourceEvent">
      <p>Дата и время события сохранятся.</p>
      <EventForm :source="sourceEvent" editing @saved="saved('Запись изменена')" />
    </template>
    <EventForm v-if="form === 'event'" :source="sourceEvent"
      @saved="saved(journalDay ? 'Запись добавлена с текущим временем. Фильтр по дате сохранён.' : 'Запись добавлена')" />
    <CheckInForm v-if="form === 'check'" @saved="saved(isToday ? '' : 'Состояние отмечено')" />
    <template v-if="form === 'finish' && sourcePlan">
      <p>«{{ sourcePlan.goal.text }}» перейдёт в историю вместе с отметками. Позже можно будет продолжить с изменениями.</p>
      <div class="row">
        <button class="primary-button" :disabled="finishing" @click="finish">Подтвердить завершение</button>
        <button class="link" :disabled="finishing" @click="dialog?.close()">Отмена</button>
      </div>
      <p role="alert" v-if="finishError">{{ finishError }}</p>
    </template>
    <template v-if="form === 'plan' || form === 'editPlan'">
      <p v-if="form === 'editPlan'">Срок и предыдущие отметки сохранятся.</p>
      <p v-else-if="recovery.plan">Новый план заменит активный. Предыдущий план и отметки останутся в истории.</p>
      <RecoveryPlanForm :editing="form === 'editPlan'" :source="sourcePlan" @saved="saved('План сохранён')" />
    </template>
  </dialog>
</template>

<script setup lang="ts">
import { useDailyStore } from "./stores/daily";
import { computed, watch, defineAsyncComponent, nextTick, onMounted, onUnmounted, ref } from "vue";
import AssessmentView from "./components/AssessmentView.vue";
import PlanArchive from "./components/PlanArchive.vue";
import { finishPlan } from "./api/client";
import type { EnergyEvent, RecoveryPlan } from "./api/types";
import EventForm from "./components/EventForm.vue";
import JournalList from "./components/JournalList.vue";
import InsightsSection from "./components/InsightsSection.vue";
import DailyHistory from "./v2/DailyHistory.vue";
import StateTrends from "./v2/StateTrends.vue";
import EffectWeek from "./v2/EffectWeek.vue";
import WeekComparison from "./components/WeekComparison.vue";
import RecoveryPlanForm from "./components/RecoveryPlanForm.vue";
import RecoveryHistory from "./components/RecoveryHistory.vue";
import RecoveryPlanCard from "./components/RecoveryPlanCard.vue";
import CheckInForm from "./components/CheckInForm.vue";
import { useEnergyStore } from "./stores/energy";
import { useRecoveryStore } from "./stores/recovery";
import { todayAdjustment } from "./lib/day";
import { formatDate, formatPeriod } from "./lib/format";
import RpgNav from "./v2/RpgNav.vue";
import { authError } from "./auth/keycloak";

const demo = import.meta.env.MODE === "demo";
const DailyView = defineAsyncComponent(() => import("./v2/DailyView.vue"));
const profile = demo ? new URLSearchParams(location.search).get("profile") || "empty" : "";
function switchProfile(event: Event) {
  const params = new URLSearchParams(location.search);
  params.set("profile", (event.target as HTMLSelectElement).value);
  location.search = params.toString();
}

const pages = ["Сегодня", "Дневник", "План", "Опросы", "Аналитика"] as const;
const titles = { editPlan: "Изменить план", finish: "Завершить план?", edit: "Изменить событие", event: "Новое событие", check: "Состояние сегодня", plan: "Новый план" };
const headings = { Сегодня: "Сегодня", Дневник: "Дневник", Аналитика: "Аналитика", План: "План восстановления", Опросы: "Опросы" };
const active = ref<typeof pages[number]>("Сегодня");
const routes = ["today", "diary", "plan", "surveys", "week"];
const daily = useDailyStore();
const level = computed(() => daily.data?.progress?.level ?? 0);
const savedSections = computed(() => daily.data?.progress?.saved);
const canDiary = computed(() => level.value >= 6 || !!savedSections.value?.diary);
const canPlan = computed(() => level.value >= 11 || !!savedSections.value?.plans);
const canLoad = computed(() => level.value >= 13);
const canReadCheckIns = computed(() => canLoad.value || !!savedSections.value?.checkIns);
const canWeek = computed(() => level.value >= 8);
const available = computed(() => pages.filter(page => ({
  "Сегодня": true,
  "Дневник": canDiary.value,
  "Аналитика": canWeek.value,
  "План": canPlan.value,
  "Опросы": level.value >= 9 || !!savedSections.value?.weekly || !!savedSections.value?.bat,
})[page]));
watch(() => daily.data?.progress?.level, (level, previous) => {
  if (level !== undefined && previous === undefined) followRpgLink();
});
function followRpgLink() {
  if (!daily.data?.progress) return;
  const page = pages[routes.indexOf(location.hash.slice(1))] ?? "Сегодня";
  navigate(page, history.state?.day ?? "", false, history.state?.factorIds);
}
onMounted(() => {
  followRpgLink();
  window.addEventListener("popstate", followRpgLink);
});
onUnmounted(() => window.removeEventListener("popstate", followRpgLink));
const isToday = computed(() => active.value === "Сегодня");
const form = ref<keyof typeof titles | null>(null);
const dialog = ref<HTMLDialogElement>();
const today = ref(new Date());
const notice = ref("");
const loading = ref(true);
const loadingEnergy = ref(true);
const energy = useEnergyStore();
const recovery = useRecoveryStore();
const latest = computed(() => todayAdjustment(recovery.plan?.dailyAdjustment, today.value));
const period = computed(() => {
  const range = energy.insights?.period;
  return range ? formatPeriod(new Date(range.startAt), new Date(range.endAt)) : "За 7 дней";
});

const journalDay = ref("");
const factorIds = ref<string[]>([]);
watch(factorIds, ids => {
  if (!ids.length && history.state?.factorIds?.length) history.replaceState({day:journalDay.value}, "");
});
function navigate(page: typeof active.value, day = "", push = true, ids:string[] = []) {
  if (!available.value.includes(page)) {
    history.replaceState({}, "", "#today");
    page = "Сегодня";
    day = "";
  }
  if (push && (page !== active.value || day !== journalDay.value)) {
    history.pushState({ day, factorIds: [...ids] }, "", "#" + routes[pages.indexOf(page)]);
  }
  factorIds.value = page === "Дневник" ? ids : [];
  journalDay.value = day;
  active.value = page;
  notice.value = "";
  window.scrollTo(0, 0);
}

const sourcePlan = ref<RecoveryPlan>();
const finishing = ref(false);
const finishError = ref("");
async function finish() {
  if (!sourcePlan.value || finishing.value) return;
  finishing.value = true;
  try {
    await finishPlan(sourcePlan.value.id);
    saved("План завершён и сохранён в истории");
    await recovery.refreshRecovery(canReadCheckIns.value);
  } catch (e) { finishError.value = (e as Error).message; }
  finally { finishing.value = false; }
}
function resume(plan: RecoveryPlan) {
  void open("plan", undefined, plan);
}

const sourceEvent = ref<EnergyEvent>();
async function open(kind: keyof typeof titles, source?: EnergyEvent, plan?: RecoveryPlan) {
  finishError.value = "";
  sourcePlan.value = kind === "finish" ? recovery.plan ?? undefined : plan;
  sourceEvent.value = source;
  form.value = kind;
  notice.value = "";
  await nextTick();
  dialog.value?.showModal();
}

function saved(message: string) {
  dialog.value?.close();
  notice.value = message;
  refreshDate();
}

async function reloadPlan() {
  loading.value = true;
  try {
    await recovery.refreshRecovery(canReadCheckIns.value);
  } finally {
    loading.value = false;
  }
}

let timer: number;
watch([canPlan, canReadCheckIns], ([open]) => {
  if (open) void reloadPlan();
}, { immediate: true });
watch([canDiary, canWeek], ([open, week]) => {
  if (!open) return;
  void energy.refreshEnergy(week).finally(() => { loadingEnergy.value = false; });
}, { immediate: true });

onMounted(() => {
  timer = window.setInterval(refreshDate, 30000);
  document.addEventListener("visibilitychange", refreshDate);
});
function refreshDate() {
  const now = new Date();
  if (today.value.toDateString() !== now.toDateString()) {
    if (canPlan.value) void recovery.refreshRecovery(canReadCheckIns.value);
    if (canDiary.value) void energy.refreshEnergy(canWeek.value);
  }
  today.value = now;
}
onUnmounted(() => {
  window.clearInterval(timer);
  document.removeEventListener("visibilitychange", refreshDate);
});
</script>
