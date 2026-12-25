<template>
  <section class="assessment">
    <p>Опрос для самонаблюдения. Он не заменяет медицинскую диагностику.</p>
    <p v-if="!data && busy" role="status">Загружаем опрос…</p>
    <div v-if="data" class="steps" :class="{ preview: step === 'zones' }">
      <form v-if="step !== 'result'" @submit.prevent="submit">
        <h2>{{ step === 'context' ? '1 из 2 · Условия недели' : '2 из 2 · Самочувствие' }}</h2>
        <p>Как часто за последние 7 дней это было с вами?</p>
        <label v-for="(item, i) in questions" :key="item.title">
          {{ item.question }}
          <select v-model="answers[i]" :disabled="busy">
            <option disabled :value="null">Выберите частоту</option>
            <option v-for="(text, n) in frequency" :key="n" :value="n">{{ text }}</option>
          </select>
        </label>
        <p v-if="step === 'zones'">После сохранения оба шага появятся в истории. В демо используйте вымышленные ответы.</p>
        <button class="primary-button" :disabled="busy">{{ step === 'context' ? 'Посмотреть факторы' : 'Сохранить оценку' }}</button>
        <button v-if="step === 'zones'" type="button" :disabled="busy" @click="go('context')">Назад</button>
        <button v-if="data.history.length" type="button" :disabled="busy" @click="go('result')">К истории</button>
      </form>
      <template v-else-if="selected">
        <div class="adjustment">
          <small>{{ date(selected.createdAt) }}</small>
          <h2>Ориентировочный риск · {{ selected.risk }}</h2>
          <p>Это условная шкала частоты, клинически она не проверена.</p>
          <details>
            <summary>Как получен результат</summary>
            <p>Четыре ответа о самочувствии дают от 0 до 3 баллов каждый по порядку вариантов. Среднее ниже 1 — низкий уровень, от 1 до 2 (не включая 2) — средний, от 2 — высокий. Контекст в расчёт не входит.</p>
          </details>
          <p v-if="selected.changes">Изменения относительно предыдущей оценки</p>
          <p v-for="(zone, i) in data.zones" :key="zone.title">
            <strong>{{ zone.title }}</strong> · {{ frequency[selected.zones[i]] }}
            <span v-if="selected.changes"> · {{ selected.changes[i] }}</span>
          </p>
        </div>
        <button class="primary-button" @click="restart">Пройти ещё раз</button>
        <details>
          <summary>История оценок · {{ data.history.length }}</summary>
          <button v-for="(row, i) in data.history" :key="row.id" @click="index = i; go('result')">
            {{ date(row.createdAt) }} · {{ row.risk }} риск · {{ data.factors[row.ranking[0]].title }} — {{ frequency[row.factors[row.ranking[0]]] }}
          </button>
        </details>
      </template>
      <section v-if="step !== 'context'" class="map">
        <h2>Карта факторов</h2>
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
  </section>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { loadAssessments, previewFactors, saveAssessment } from "../api/client";
import type { AssessmentData } from "../api/types";

const frequency = ["Ни разу", "1–2 дня", "3–4 дня", "5–7 дней"];
const data = ref<AssessmentData | null>(null);
const step = ref<"context" | "zones" | "result">("context");
const factors = ref<(number | null)[]>([]);
const zones = ref<(number | null)[]>([]);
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

function go(to: typeof step.value) {
  step.value = to;
  error.value = "";
  window.scrollTo(0, 0);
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
      ranking.value = await previewFactors(factors.value as number[]) ?? [];
      go("zones");
    } else {
      data.value = await saveAssessment(factors.value as number[], zones.value as number[]);
      index.value = 0;
      go("result");
    }
  });
}
void load();
</script>

<style scoped>
.assessment { max-width: 680px; margin: auto; }
label, details button { display: block; margin: 16px 0; text-align: left; }
button { margin: 12px 16px 12px 0; }
summary { padding: 12px 0; font-weight: 600; color: var(--accent); }
.steps { display: flex; flex-direction: column; gap: 24px; }
.preview .map { order: -1; }
.map details { border-bottom: 1px solid var(--line); }
</style>
