<template>
  <section class="bat">
    <h2>BAT-12 для работающих</h2>
    <p v-if="loading" role="status">Загружаем историю…</p>
    <button v-else-if="!ready" @click="load">Повторить загрузку</button>
    <template v-else-if="current">
      <div class="adjustment">
        <small>{{ date(current.createdAt) }} · Общий балл</small>
        <div class="row">
          <h3>{{ format(current.total) }} из 5</h3>
          <strong v-if="current.change" class="delta">{{ delta(current.change.total) }}</strong>
        </div>
        <small v-if="current.change" class="baseline">Изменения с {{ date(current.change.previousAt) }}</small>
        <small v-else class="baseline">Первое прохождение. Более ранних результатов нет.</small>
        <div v-for="(group, i) in bat.groups" :key="group" class="score">
          <span>{{ group }}</span>
          <strong>{{ format(current.scales[i]) }}</strong>
          <span v-if="current.change" class="delta">{{ delta(current.change.scales[i]) }}</span>
        </div>
      </div>
      <p>Чем выше балл, тем чаще вы отмечали эти проявления. Общий балл — среднее всех 12 ответов, каждая шкала — среднее трёх. Результат не является диагнозом.</p>
      <button class="primary-button" @click="current = null">Пройти BAT-12 ещё раз</button>
      <details>
        <summary>История BAT-12 · {{ history.length }}</summary>
        <button v-for="row in history" :key="row.id" :aria-current="row.id === current.id" @click="show(row)">
          {{ date(row.createdAt) }} · {{ format(row.total) }} из 5
        </button>
      </details>
    </template>
    <form v-else @submit.prevent="submit">
      <p>{{ bat.instruction }}</p>
      <small>В демо используйте вымышленные ответы. После сохранения они попадут в отдельную историю BAT-12.</small>
      <div class="counter row">
        <span aria-live="polite">Ответы · {{ count }} из 12</span>
        <progress :value="count" max="12" aria-label="Ответы BAT-12"></progress>
      </div>
      <fieldset v-for="(item, i) in bat.items" :key="item.number" :disabled="saving">
        <legend>{{ i + 1 }}. {{ item.text }}</legend>
        <div class="options">
          <label v-for="(option, n) in bat.options" :key="option">
            <input v-model="answers[i]" type="radio" :name="'bat-' + i" :value="n + 1" @change="error = ''">
            <span>{{ option }}</span>
          </label>
        </div>
      </fieldset>
      <button class="primary-button" :disabled="saving">Сохранить BAT-12</button>
      <button v-if="history.length" type="button" :disabled="saving" @click="show(history[0])">К результатам</button>
      <button v-if="count" type="button" :disabled="saving" @click="reset">Очистить ответы</button>
    </form>
    <p v-if="error" role="alert">{{ error }}</p>
    <small v-if="storageError">Автосохранение недоступно. Не закрывайте форму.</small>
    <small class="source">
      <a :href="bat.source" target="_blank" rel="noopener noreferrer">Русский бланк BAT</a> ·
      Schaufeli, W. B., Desart, S., &amp; De Witte, H. (2020).
      <a href="https://doi.org/10.3390/ijerph17249495" target="_blank" rel="noopener noreferrer">Burnout Assessment Tool (BAT) – Development, Validity and Reliability.</a>
      IJERPH, 17, 9495.
    </small>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { loadBat, saveBat, type BatResult } from "../api/client";
import { assessmentDraftKey } from "../auth/keycloak";
import bat from "../lib/bat12.ru.json";

const history = ref<BatResult[]>([]);
const current = ref<BatResult | null>(null);
const answers = ref<(number | null)[]>(Array(12).fill(null));
const count = computed(() => answers.value.filter(a => a !== null).length);
const loading = ref(false);
const ready = ref(false);
const saving = ref(false);
const error = ref("");
const storageError = ref(false);
const key = assessmentDraftKey()?.replace("assessment:v1", "bat12:ru-work-v1");
const format = (n: number) => n.toFixed(2).replace(".", ",");
const delta = (n: number) => n === 0 ? "Без изменений" : (n > 0 ? "+" : "−") + format(Math.abs(n));
const date = (iso: string) => new Date(iso).toLocaleString("ru-RU");

watch(answers, values => {
  if (!key) return;
  try {
    if (count.value) sessionStorage.setItem(key, JSON.stringify({ values, latest: history.value[0]?.id }));
    else sessionStorage.removeItem(key);
  } catch { storageError.value = true; }
}, { deep: true });

async function load() {
  loading.value = true;
  error.value = "";
  try {
    history.value = await loadBat() ?? [];
    ready.value = true;
    current.value = history.value[0] ?? null;
    if (!key) return;
    try {
      const draft = JSON.parse(sessionStorage.getItem(key) ?? "null");
      if (draft && draft.latest === history.value[0]?.id && Array.isArray(draft.values) &&
          draft.values.length === 12 && draft.values.every((v: unknown) => v === null || [1,2,3,4,5].includes(v as number))) {
        answers.value = draft.values;
        current.value = null;
      } else sessionStorage.removeItem(key);
    } catch { storageError.value = true; }
  } catch (e) { error.value = (e as Error).message; }
  finally { loading.value = false; }
}
function reset() {
  answers.value = Array(12).fill(null);
  error.value = "";
}
function show(row: BatResult) {
  current.value = row;
  error.value = "";
  window.scrollTo(0, 0);
}
async function submit() {
  if (saving.value) return;
  if (count.value !== 12) {
    error.value = "Заполните все 12 ответов. Пропущены пункты " +
      answers.value.flatMap((a, i) => a === null ? [i + 1] : []).join(", ");
    return;
  }
  saving.value = true;
  try {
    const result = await saveBat(answers.value as number[]);
    if (!result) throw new Error("Не получен результат BAT-12.");
    history.value.unshift(result);
    reset();
    show(result);
  } catch (e) { error.value = (e as Error).message; }
  finally { saving.value = false; }
}
void load();
</script>

<style scoped>
.bat { margin-top: 24px; }
.counter { position: sticky; top: 0; z-index: 1; padding: 12px 0; background: var(--paper); }
progress { width: 45%; accent-color: var(--accent); }
fieldset { border: 0; padding: 0; margin: 18px 0 26px; min-width: 0; }
legend { font-weight: 600; margin-bottom: 10px; }
.options { display: grid; grid-template-columns: repeat(5, 1fr); gap: 6px; }
label { position: relative; }
.options input { position: absolute; inset: 0; opacity: 0; height: 100%; margin: 0; cursor: pointer; }
label span { display: grid; place-items: center; min-height: 46px; font-size: 15px; border: 1px solid var(--muted); border-radius: 14px; }
input:checked + span { color: white; background: var(--accent); }
input:focus-visible + span { outline: 3px solid var(--accent); outline-offset: 2px; }
.baseline { margin-bottom: 12px; }
.score {
  display: grid; grid-template-columns: 1fr auto; align-items: center;
  gap: 4px 12px; padding: 10px 0; border-top: 1px solid var(--line);
}
.score:has(.delta) { grid-template-columns: 1fr auto 118px; }
.delta { color: var(--accent); text-align: right; font-size: 14px; font-variant-numeric: tabular-nums; }
details button { display: block; }
details button[aria-current="true"] { text-decoration: underline; }
@media (max-width: 540px) {
  .score:has(.delta) { grid-template-columns: 1fr auto; }
  .score .delta { grid-column: 1 / -1; }
}
h3 { font: 34px var(--serif); margin: 10px 0 20px; }
button { margin: 8px 12px 8px 0; }
summary, .source { margin-top: 20px; }
a { color: inherit; }
@media (max-width: 610px) {
  .options { grid-template-columns: repeat(6, 1fr); }
  label { grid-column: span 2; }
  label:nth-child(n+4) { grid-column: span 3; }
}
</style>
