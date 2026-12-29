<template>
  <aside v-if="demo" class="demo">
    <label>Демо · временные данные
      <select :value="profile" @change="switchProfile">
        <option value="empty">Новый пользователь</option>
        <option value="start">Первые три дня</option>
        <option value="month">Месяц</option>
        <option value="busy">Высокая нагрузка</option>
        <option value="recovery">Восстановление</option>
        <option value="edge">Длинные записи и пропуски</option>
      </select>
    </label>
  </aside>
  <PreviewNav v-if="preview" :pages="pages" :active="active" :classic="alternate.href" @select="navigate" />
  <header v-else>
    <span class="logo">BeOK<a v-if="isToday" class="version" :href="alternate.href">{{ rpg ? 'Классика v1' : 'RPG v2' }}</a></span>
    <nav aria-label="Разделы">
      <button v-for="page in pages" :key="page" :aria-current="page === active ? 'page' : undefined"
        @click="navigate(page)">{{ page }}</button>
    </nav>
    <details v-if="authEnabled && currentUsername" class="account">
      <summary :aria-label="'Профиль ' + currentUsername">{{ currentUsername[0]?.toUpperCase() }}</summary>
      <div>{{ currentUsername }}<button @click="logout">Выйти</button></div>
    </details>
  </header>
  <main>
    <div class="row title">
      <h1>{{ preview ? headings[active] : active }}</h1>
      <small v-if="!journalDay">{{ active === 'Неделя' ? period : formatDate(today, { weekday: "short", month: "long" }) }}</small>
    </div>
    <p v-if="authError" role="alert">{{ authError }}</p>
    <p v-if="energy.error && active !== 'План' && active !== 'Самооценка'" role="alert">
      {{ energy.error }} <button @click="energy.refreshEnergy()">Повторить загрузку</button>
    </p>
    <p v-if="recovery.error && (isToday || active === 'План')" role="alert">
      {{ recovery.error }} <button @click="reloadPlan">Повторить загрузку</button>
    </p>
    <p role="status" class="notice">{{ notice }}</p>

    <DailyView v-if="rpg" v-show="isToday" :today="today" />
    <section v-if="preview && isToday && !loading && !recovery.error" class="camp">
      <div>
        <small>План восстановления</small>
        <h2>{{ recovery.plan?.goal.text ?? "Нужен план на ближайшие дни?" }}</h2>
        <p v-if="!recovery.plan">Выберите цель и несколько шагов. Их можно менять в любой момент.</p>
        <p v-else-if="latest">Энергия {{ latest.energy }}/5 · Стресс {{ latest.stress }}/5{{ latest.suggestSimplification && recovery.plan.loadScore === latest.baselineLoad ? " · Можно сократить список дел" : "" }}</p>
        <p v-else>Отметьте стресс и нагрузку, чтобы выбрать посильные шаги.</p>
      </div>
      <div>
        <button v-if="!recovery.plan" class="primary-button" @click="open('plan')">Создать план</button>
        <template v-else>
          <button class="link" @click="navigate('План')">К шагам плана →</button>
          <button v-if="!latest" class="link" @click="open('check')">Оценить нагрузку</button>
        </template>
      </div>
    </section>
    <section v-if="!rpg && isToday" class="hero">
      <div class="copy">
        <small>{{ recovery.plan ? "План восстановления" : "Журнал энергии" }}</small>
        <template v-if="loading || recovery.error">
          <h2>{{ loading ? 'Загружаем план…' : 'План недоступен' }}</h2>
        </template>
        <template v-else-if="!recovery.plan">
          <h2>Что сегодня повлияло на ваши силы?</h2>
          <p>Запишите, что утомило или помогло восстановиться. За неделю вы увидите, что повторяется.</p>
          <button class="primary-button" @click="open('event')">＋ Добавить событие</button>
          <p>Хотите попробовать поменять привычки? План восстановления поможет выбрать цель и отмечать небольшие шаги каждый день.</p>
          <button class="link" @click="open('plan')">Создать план</button>
        </template>
        <template v-else-if="latest">
          <h2>Состояние отмечено</h2>
          <p>Энергия {{ latest.energy }}/5 · Стресс {{ latest.stress }}/5</p>
          <p v-if="latest.suggestSimplification && recovery.plan.loadScore === latest.baselineLoad">В плане можно выбрать, что оставить на сегодня.</p>
          <button class="primary-button" @click="navigate('План')">Посмотреть план</button>
        </template>
        <template v-else>
          <h2>Как вы себя чувствуете?</h2>
          <p>Отметьте энергию и стресс, чтобы подобрать нагрузку на сегодня.</p>
          <button class="primary-button" @click="open('check')">Отметить состояние</button>
        </template>
      </div>
    </section>

    <template v-if="isToday || active === 'Журнал'">
      <div class="row">
        <h2>{{ isToday ? "События дня" : journalDay ? "События за день" : "Все события" }}</h2>
        <button v-if="rpg || !isToday || recovery.plan || recovery.error" class="link" @click="open('event')">＋ Добавить событие</button>
      </div>
      <p v-if="loadingEnergy" role="status">Загружаем записи…</p>
      <JournalList v-else-if="!energy.error || energy.events.length" :key="active" :compact="preview" v-model:local-day="journalDay" @repeat="open('event', $event)" @edit="open('edit', $event)" :today="isToday ? today : undefined" />
      <button v-if="isToday" class="link more" @click="navigate('Журнал')">{{ preview ? 'Открыть дневник →' : 'Весь журнал →' }}</button>
    </template>
    <template v-else-if="active === 'Неделя'">
      <p v-if="loadingEnergy" role="status">Загружаем обзор…</p>
      <template v-else-if="energy.insights">
        <template v-if="energy.insights.summary.drainerCount || energy.insights.summary.restorerCount">
          <InsightsSection :insights="energy.insights" @day="navigate('Журнал', $event)" />
        </template>
        <section v-else-if="!energy.error" class="adjustment">
          <h2>За эти семь дней записей пока нет</h2>
          <p>Добавьте событие, чтобы увидеть, что забирает силы и что помогает их вернуть.</p>
          <button class="link" @click="open('event')">＋ Добавить событие</button>
        </section>
        <WeekComparison v-if="energy.insights.comparison" :insights="energy.insights" />
      </template>
    </template>
    <AssessmentView v-else-if="active === 'Самооценка'" />
    <template v-else-if="!loading && !recovery.error">
      <RecoveryPlanCard :plan="recovery.plan" :check-ins-count="recovery.checkIns.length" />
      <div class="row controls">
        <button v-if="recovery.plan" class="primary-button" @click="open('check')">Отметить состояние</button>
        <button :class="recovery.plan ? 'link' : 'primary-button'" @click="open('plan')">
          {{ recovery.plan ? 'Заменить план' : 'Создать план' }}
        </button>
        <button v-if="recovery.plan" class="link" @click="open('editPlan', undefined, recovery.plan)">Изменить план</button>
        <button v-if="recovery.plan" class="link" @click="open('finish')">Завершить план</button>
      </div>
      <RecoveryHistory v-if="recovery.plan" :entries="recovery.checkIns" />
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
import { computed, defineAsyncComponent, nextTick, onMounted, onUnmounted, ref, watchEffect } from "vue";
import AssessmentView from "./components/AssessmentView.vue";
import PlanArchive from "./components/PlanArchive.vue";
import { finishPlan } from "./api/client";
import type { EnergyEvent, RecoveryPlan } from "./api/types";
import EventForm from "./components/EventForm.vue";
import JournalList from "./components/JournalList.vue";
import InsightsSection from "./components/InsightsSection.vue";
import WeekComparison from "./components/WeekComparison.vue";
import RecoveryPlanForm from "./components/RecoveryPlanForm.vue";
import RecoveryHistory from "./components/RecoveryHistory.vue";
import RecoveryPlanCard from "./components/RecoveryPlanCard.vue";
import CheckInForm from "./components/CheckInForm.vue";
import { useEnergyStore } from "./stores/energy";
import { useRecoveryStore } from "./stores/recovery";
import { todayAdjustment } from "./lib/day";
import { formatDate, formatPeriod } from "./lib/format";
import { authEnabled, authError, currentUsername, logout } from "./auth/keycloak";

const demo = import.meta.env.MODE === "demo";
const DailyView = defineAsyncComponent(() => import("./v2/DailyView.vue"));
const ui = new URLSearchParams(location.search).get("ui");
const preview = demo && ui === "preview";
const PreviewNav = demo ? defineAsyncComponent(() => import("./preview/PreviewNav.vue")) : undefined;
const rpg = preview || ui === "v2";
const alternate = new URL(location.href);
if (rpg) alternate.searchParams.delete("ui");
else alternate.searchParams.set("ui", "v2");
const profile = demo ? new URLSearchParams(location.search).get("profile") || "month" : "";
function switchProfile(event: Event) {
  const params = new URLSearchParams(location.search);
  params.set("profile", (event.target as HTMLSelectElement).value);
  location.search = params.toString();
}

const pages = ["Сегодня", "Журнал", "Неделя", "План", "Самооценка"] as const;
const titles = { editPlan: "Изменить план", finish: "Завершить план?", edit: "Изменить событие", event: "Новое событие", check: "Состояние сегодня", plan: "Новый план" };
const headings = { Сегодня: "Сегодня", Журнал: "Дневник", Неделя: "Моя неделя", План: "План восстановления", Самооценка: "Опросы" };
const active = ref<typeof pages[number]>("Сегодня");
const routes = ["today", "diary", "week", "plan", "surveys"];
function followPreviewLink() {
  const page = pages[routes.indexOf(location.hash.slice(1))] ?? "Сегодня";
  navigate(page, history.state?.day ?? "", false);
}
if (preview) {
  document.body.classList.add("expedition");
  onMounted(() => {
    followPreviewLink();
    window.addEventListener("popstate", followPreviewLink);
  });
  onUnmounted(() => {
    document.body.classList.remove("expedition");
    window.removeEventListener("popstate", followPreviewLink);
  });
  alternate.hash = "";
}
const isToday = computed(() => active.value === "Сегодня");
watchEffect(() => document.body.classList.toggle("rpg", preview || (rpg && isToday.value)));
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
function navigate(page: typeof active.value, day = "", push = true) {
  if (preview && push && (page !== active.value || day !== journalDay.value)) {
    history.pushState({ day }, "", "#" + routes[pages.indexOf(page)]);
  }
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
    await recovery.refreshRecovery();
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
    await recovery.refreshRecovery();
  } finally {
    loading.value = false;
  }
}

let timer: number;
onMounted(() => {
  void reloadPlan();
  void energy.refreshEnergy().finally(() => { loadingEnergy.value = false; });
  timer = window.setInterval(refreshDate, 30000);
  document.addEventListener("visibilitychange", refreshDate);
});
function refreshDate() {
  const now = new Date();
  if (today.value.toDateString() !== now.toDateString()) {
    void recovery.refreshRecovery();
    void energy.refreshEnergy();
  }
  today.value = now;
}
onUnmounted(() => {
  window.clearInterval(timer);
  document.removeEventListener("visibilitychange", refreshDate);
});
</script>
