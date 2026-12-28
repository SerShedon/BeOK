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
  <header>
    <span class="logo">BeOK</span>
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
      <h1>{{ active }}</h1>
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

    <section v-if="isToday" class="hero">
      <div class="copy">
        <small>План на день</small>
        <template v-if="loading || recovery.error">
          <h2>{{ loading ? 'Загружаем план…' : 'План недоступен' }}</h2>
        </template>
        <template v-else-if="!recovery.plan">
          <h2>С чего начнём?</h2>
          <p>Выберите одну цель и небольшие шаги. С планом можно отмечать состояние и менять нагрузку.</p>
          <button class="primary-button" @click="open('plan')">Создать план</button>
        </template>
        <template v-else-if="latest">
          <h2>Состояние отмечено</h2>
          <p>Энергия {{ latest.energy }}/5 · Стресс {{ latest.stress }}/5</p>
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
        <button class="link" @click="open('event')">＋ Добавить событие</button>
      </div>
      <p v-if="loadingEnergy" role="status">Загружаем записи…</p>
      <JournalList v-else-if="!energy.error || energy.events.length" :key="active" v-model:utc-day="journalDay" @repeat="open('event', $event)" @edit="open('edit', $event)" :today="isToday ? today : undefined" />
      <button v-if="isToday" class="link more" @click="navigate('Журнал')">Весь журнал →</button>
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
      </div>
      <RecoveryHistory v-if="recovery.plan" :entries="recovery.checkIns" />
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
    <template v-if="form === 'plan'">
      <p v-if="recovery.plan">Новый план заменит активный. Отметки предыдущего плана больше не будут видны.</p>
      <RecoveryPlanForm @saved="saved('План сохранён')" />
    </template>
  </dialog>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref } from "vue";
import AssessmentView from "./components/AssessmentView.vue";
import type { EnergyEvent } from "./api/types";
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
const profile = demo ? new URLSearchParams(location.search).get("profile") || "month" : "";
function switchProfile(event: Event) {
  location.search = new URLSearchParams({ profile: (event.target as HTMLSelectElement).value }).toString();
}

const pages = ["Сегодня", "Журнал", "Неделя", "План", "Самооценка"] as const;
const titles = { edit: "Изменить событие", event: "Новое событие", check: "Состояние сегодня", plan: "Новый план" };
const active = ref<typeof pages[number]>("Сегодня");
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
function navigate(page: typeof active.value, day = "") {
  journalDay.value = day;
  active.value = page;
  notice.value = "";
  window.scrollTo(0, 0);
}

const sourceEvent = ref<EnergyEvent>();
async function open(kind: keyof typeof titles, source?: EnergyEvent) {
  sourceEvent.value = source;
  form.value = kind;
  notice.value = "";
  await nextTick();
  dialog.value?.showModal();
}

function saved(message: string) {
  dialog.value?.close();
  notice.value = message;
  today.value = new Date();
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
  timer = window.setInterval(() => { today.value = new Date(); }, 30000);
});
onUnmounted(() => window.clearInterval(timer));
</script>
