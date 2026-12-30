<template>
  <section class="assessment">
    <p>Опрос для самонаблюдения. Он не заменяет медицинскую диагностику.</p>
    <div v-if="showBat" class="segmented-control" role="group" aria-label="Вид опроса">
      <button class="segment" :class="{ 'is-active': !bat }" :aria-pressed="!bat" @click="bat = false">За неделю</button>
      <button class="segment" :class="{ 'is-active': bat }" :aria-pressed="bat" @click="bat = true">Выгорание · BAT-12</button>
    </div>
    <BatAssessment v-if="bat" />
    <div v-show="!bat">
    <p v-if="!data && busy" role="status">Загружаем опрос…</p>
    <div v-if="data" class="steps" :class="{ preview: showMap && step === 'zones' }">
      <form v-if="step !== 'result'" @submit.prevent="submit">
        <h2 ref="stepHeading" tabindex="-1">{{ step === 'context' ? '1 из 2 · Условия недели' : '2 из 2 · Самочувствие' }}</h2>
        <p>Как часто за последние 7 дней это было с вами?</p>
        <div class="row">
          <small aria-live="polite">Ответы · {{ count }} из {{ total }}</small>
          <progress aria-label="Заполнено вопросов" :value="count" :max="total"></progress>
        </div>
        <small>{{ storageError ? "Черновик недоступен. Не закрывайте страницу." : "Черновик сохраняется в этой вкладке." }}</small>
        <fieldset v-for="(item, i) in questions" :key="item.title" :disabled="busy">
          <legend>{{ item.question }}</legend>
          <div class="choices">
            <label v-for="(text, n) in frequency" :key="n">
              <input v-model="answers[i]" type="radio" :name="step + i" :value="n" @change="error = ''">
              <span>{{ text }}</span>
            </label>
          </div>
        </fieldset>
        <p v-if="step === 'zones'">После сохранения оба шага появятся в истории. В демо используйте вымышленные ответы.</p>
        <button class="primary-button" :disabled="busy">{{ step === 'context' ? (showMap ? 'Посмотреть факторы' : 'Перейти к самочувствию') : 'Сохранить оценку' }}</button>
        <button v-if="step === 'zones'" type="button" :disabled="busy" @click="go('context')">Назад</button>
        <button v-if="data.history.length" type="button" :disabled="busy" @click="go('result')">К истории</button>
        <button v-if="count" type="button" :disabled="busy" @click="restart">Очистить ответы</button>
      </form>
      <template v-else-if="selected">
        <div class="adjustment">
          <small>{{ date(selected.createdAt) }}</small>
          <h2>Самочувствие за неделю</h2>
          <p v-if="selected.changes">Изменения относительно предыдущей оценки</p>
          <p v-for="(zone, i) in data.zones" :key="zone.title">
            <strong>{{ zone.title }}</strong> · {{ frequency[selected.zones[i]] }}
            <span v-if="selected.changes"> · {{ selected.changes[i] }}</span>
          </p>
        </div>
        <button v-if="count" class="primary-button" @click="go(lastStep)">Продолжить опрос</button>
        <button v-else class="primary-button" @click="restart">Пройти ещё раз</button>
        <details>
          <summary>История оценок · {{ data.history.length }}</summary>
          <button v-for="(row, i) in data.history" :key="row.id" @click="index = i; go('result')">
            {{ date(row.createdAt) }}<span v-if="showMap"> · {{ data.factors[row.ranking[0]].title }} — {{ frequency[row.factors[row.ranking[0]]] }}</span>
          </button>
        </details>
      </template>
      <section v-if="showMap && step !== 'context'" class="map">
        <h2 ref="mapHeading" tabindex="-1">Карта факторов</h2>
        <p>Сначала самые частые. Откройте фактор, чтобы узнать, что можно попробовать сегодня.</p>
        <details v-for="i in order" :key="i">
          <summary>{{ data.factors[i].title }} · {{ frequency[scores[i]] }}</summary>
          <p>«{{ data.factors[i].question }}» — {{ frequency[scores[i]] }}.</p>
          <p>{{ data.factors[i].explanation }}</p>
          <p v-if="scores[i]"><strong>Шаг на сегодня.</strong> {{ data.factors[i].action }}</p>
        </details>
      </section>
    </div>
    <p v-if="error" role="alert">{{ error }}</p>
    <button v-if="!data && !busy" @click="load">Повторить загрузку</button>
    </div>
  </section>
</template>

<script setup lang="ts">
import { assessmentDraftKey } from "../auth/keycloak";
import { computed, nextTick, ref, watch } from "vue";
import { loadAssessments, previewFactors, saveAssessment } from "../api/client";
import type { AssessmentData } from "../api/types";

import BatAssessment from "./BatAssessment.vue";

const props=defineProps<{showMap:boolean;showBat:boolean}>();
const stepHeading=ref<HTMLElement>();
const bat = ref(false);
const frequency = ["Ни разу", "1–2 дня", "3–4 дня", "5–7 дней"];
const data = ref<AssessmentData | null>(null);
const step = ref<"context" | "zones" | "result">("context");
const factors = ref<(number | null)[]>([]);
const zones = ref<(number | null)[]>([]);
const mapHeading = ref<HTMLElement>();
const ranking = ref<number[]>([]);
const index = ref(0);
const busy = ref(false);
const error = ref("");
const selected = computed(() => data.value?.history[index.value]);
const questions = computed(() => step.value === "context" ? data.value?.factors : data.value?.zones);
const answers = computed(() => step.value === "context" ? factors.value : zones.value);
const order = computed(() => step.value === "result" ? selected.value?.ranking : ranking.value);
const scores = computed(() => step.value === "result" ? selected.value!.factors : factors.value as number[]);
const date = (iso: string) => new Date(iso).toLocaleString("ru-RU");

const count = computed(() => [...factors.value, ...zones.value].filter(v => v !== null).length);
const total = computed(() => (data.value?.factors.length ?? 0) + (data.value?.zones.length ?? 0));
const key = assessmentDraftKey();
const storageError = ref(!key);

function clearDraft() {
  try { if (key) sessionStorage.removeItem(key); }
  catch { storageError.value = true; }
}
watch([factors, zones, step], () => {
  if (!key || step.value === "result" || !data.value) return;
  if (!count.value) return clearDraft();
  try {
    sessionStorage.setItem(key, JSON.stringify({
      factors: factors.value, zones: zones.value, step: step.value,
      latest: data.value.history[0]?.id ?? null,
    }));
  } catch { storageError.value = true; }
}, { deep: true });

function valid(values: unknown, length: number): values is (number | null)[] {
  return Array.isArray(values) && values.length === length &&
    values.every(v => v === null || (Number.isInteger(v) && v >= 0 && v < frequency.length));
}
async function resume() {
  if (!key || !data.value) return false;
  let saved;
  try { saved = JSON.parse(sessionStorage.getItem(key) ?? "null"); }
  catch { storageError.value = true; return false; }
  if (!saved || saved.latest !== (data.value.history[0]?.id ?? null) ||
      !valid(saved.factors, data.value.factors.length) || !valid(saved.zones, data.value.zones.length)) return false;
  factors.value = saved.factors;
  zones.value = saved.zones;
  if (saved.step === "zones" && !factors.value.includes(null)) {
    if (props.showMap) ranking.value = await previewFactors(factors.value as number[]) ?? [];
    step.value = "zones";
  }
  return true;
}

const lastStep = ref<"context" | "zones">("context");
function go(to: typeof step.value) {
  if (step.value !== "result") lastStep.value = step.value;
  step.value = to;
  error.value = "";
  if (to === "zones") {
    void nextTick(() => {
      const heading=props.showMap ? mapHeading.value : stepHeading.value;
      heading?.focus({ preventScroll: true });
      heading?.scrollIntoView({ block: "start" });
    });
  } else {
    window.scrollTo(0, 0);
  }
}
function restart() {
  factors.value = data.value!.factors.map(() => null);
  zones.value = data.value!.zones.map(() => null);
  go("context");
}
async function request(work: () => Promise<void>) {
  if (busy.value) return;
  busy.value = true;
  error.value = "";
  try { await work(); }
  catch (e) { error.value = (e as Error).message; }
  finally { busy.value = false; }
}
function load() {
  return request(async () => {
    data.value = await loadAssessments();
    if (step.value !== "result" && await resume()) return;
    if (data.value?.history.length) go("result");
    else restart();
  });
}
function submit() {
  if (answers.value.includes(null)) {
    error.value = "Опрос неполный. Ответьте на все вопросы этого шага.";
    return;
  }
  return request(async () => {
    if (step.value === "context") {
      if (props.showMap) ranking.value = await previewFactors(factors.value as number[]) ?? [];
      go("zones");
    } else {
      data.value = await saveAssessment(factors.value as number[], zones.value as number[]);
      factors.value = [];
      zones.value = [];
      clearDraft();
      index.value = 0;
      go("result");
    }
  });
}
void load();
</script>

<style scoped>
.assessment { max-width: 680px; margin: auto; }
progress { width: 48%; height: 10px; accent-color: var(--accent); }
fieldset { border: 0; margin: 24px 0; padding: 0; min-width: 0; }
legend { font-weight: 600; padding: 0; margin-bottom: 8px; }
.choices { display: grid; grid-template-columns: repeat(4, 1fr); gap: 8px; }
label { position: relative; }
.choices input { position: absolute; inset: 0; opacity: 0; height: 100%; margin: 0; cursor: pointer; }
label span {
  display: grid; place-items: center; min-height: 46px; font-size: 15px;
  border: 1px solid var(--muted); border-radius: 14px; background: var(--surface);
}
label:hover span { background: var(--soft); }
input:checked + span { background: var(--accent); color: white; font-weight: 600; }
input:focus-visible + span { outline: 3px solid var(--accent); outline-offset: 2px; }
@media (max-width: 410px) { .choices { grid-template-columns: repeat(2, 1fr); } }
details button { display: block; margin: 16px 0; text-align: left; }
button:not(.segment) { margin: 12px 16px 12px 0; }
summary { padding: 12px 0; font-weight: 600; color: var(--accent); }
.steps { display: flex; flex-direction: column; gap: 24px; }
.preview .map { order: -1; }
.map h2 { scroll-margin-top: 24px; }
.map details { border-bottom: 1px solid var(--line); }
</style>
