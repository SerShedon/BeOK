<template>
  <section class="history" :aria-labelledby="titleId">
    <h2 :id="titleId">История восстановления</h2>
    <p v-if="!entries.length">После первой отметки здесь появятся энергия, стресс и нагрузка по плану.</p>
    <template v-else>
      <small>Сначала последние отметки · Энергия и стресс по шкале от 1 до 5</small>
      <details>
        <summary>Фильтры истории</summary>
        <div class="filters">
          <label>Местная дата<input v-model="date" type="date"></label>
          <label>Прогресс<select v-model="state">
            <option value="">Любой</option>
            <option v-for="(label, key) in progress" :key="key" :value="key">{{ label }}</option>
          </select></label>
          <label><input v-model="overload" type="checkbox"> Только с перегрузом</label>
        </div>
      </details>
      <div v-if="date || state || overload">
        <span role="status">{{ results.length ? 'Найдено отметок · ' + results.length : 'Подходящих отметок нет' }}</span>
        <button class="link" @click="reset">Сбросить фильтры</button>
      </div>
      <table v-if="results.length" :aria-labelledby="titleId">
        <thead>
          <tr><th scope="col">Отметка</th><th scope="col">Энергия</th><th scope="col">Стресс</th><th scope="col">Нагрузка</th></tr>
        </thead>
        <tbody v-for="entry in results.slice(0, limit)" :key="entry.id">
          <tr>
            <th scope="row">
              <time :datetime="entry.createdAt">
                {{ day.format(new Date(entry.createdAt)) }}
                <small>{{ clock.format(new Date(entry.createdAt)) }}</small>
              </time>
            </th>
            <td v-for="kind in metrics" :key="kind">
              {{ entry[kind] }}
              <span aria-hidden="true" :class="kind" class="meter">
                <i v-for="n in 5" :key="n" :class="{ filled: n <= entry[kind] }"></i>
              </span>
            </td>
            <td>{{ entry.loadScore }}</td>
          </tr>
          <tr>
            <td colspan="4" class="context">
              {{ progress[entry.progress] }}<strong v-if="entry.overload"> · Перегруз</strong>
            </td>
          </tr>
        </tbody>
      </table>
      <button v-if="limit < results.length" class="link" @click="limit += pageSize">Показать ещё</button>
      <button v-else-if="results.length > pageSize" class="link" @click="limit = pageSize">Свернуть историю</button>
      <details>
        <summary>Как рассчитана нагрузка?</summary>
        <p>Для каждой отметки применяем текущие правила к исходному плану. Каждый оставшийся приоритет даёт два балла, каждая практика — один. Фактическое выполнение вы отмечаете отдельно.</p>
      </details>
    </template>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import type { CheckInProgress, RecoveryCheckIn } from "../api/types";

const props = defineProps<{ entries: RecoveryCheckIn[]; id?: string }>();
const titleId = computed(() => "history-title-" + (props.id ?? "active"));
const pageSize = 5;
const limit = ref(pageSize);
const date = ref("");
const state = ref<CheckInProgress | "">("");
const overload = ref(false);
function reset() {
  date.value = "";
  state.value = "";
  overload.value = false;
  limit.value = pageSize;
}
watch([date, state, overload], () => { limit.value = pageSize; });
watch(() => props.entries.length, count => { if (!count) reset(); });
function localDate(value: string) {
  const d = new Date(value);
  return [d.getFullYear(), d.getMonth() + 1, d.getDate()].map(n => String(n).padStart(2, "0")).join("-");
}
const results = computed(() => props.entries.filter(entry =>
  (!date.value || localDate(entry.createdAt) === date.value)
  && (!state.value || entry.progress === state.value)
  && (!overload.value || entry.overload)));
const metrics = ["energy", "stress"] as const;
const progress: Record<CheckInProgress, string> = {
  "on-track": "В ритме",
  partial: "Частично выполнено",
  "off-track": "Срыв из-за перегруза",
};
const day = new Intl.DateTimeFormat("ru-RU", { day: "numeric", month: "short" });
const clock = new Intl.DateTimeFormat("ru-RU", { hour: "2-digit", minute: "2-digit" });
</script>

<style scoped>
.history { margin-top: 32px; border-top: 1px solid var(--line); padding-top: 24px; }
.history > small { margin: 8px 0 16px; }
.filters { display: grid; gap: 12px; grid-template-columns: repeat(auto-fit, minmax(min(100%, 210px), 1fr)); align-items: center; margin-bottom: 12px; }
.filters select, input[type=date] { display: block; width: 100%; min-width: 0; }
.filters input[type=checkbox] { width: auto; }
[role=status] { margin-right: 12px; }
table { width: 100%; border-collapse: collapse; table-layout: fixed; font-variant-numeric: tabular-nums; }
th, td { padding: 12px 0 0; text-align: center; }
th:first-child, .context { text-align: left; }
thead th, .context { font-size: 14px; color: var(--muted); }
thead th { padding: 12px 0; }
thead, tbody { border-bottom: 1px solid var(--line); }
time { color: var(--ink); }
time small { font-weight: 400; }
.context { padding: 4px 0 12px; }
.context strong, .stress { color: var(--loss); }
.energy { color: var(--accent); }
.meter { display: flex; gap: 3px; width: min(80%, 96px); margin: 5px auto; }
i { height: 6px; flex: 1; background: var(--line); border-radius: 4px; }
.filled { background: currentColor; }
summary { padding: 12px 0; font-weight: 600; color: var(--accent); }
@media (max-width: 380px) { thead th { font-size: 13px; } }
</style>
