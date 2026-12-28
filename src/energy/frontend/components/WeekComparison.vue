<template>
  <details>
    <summary>Сравнить две недели</summary>
    <p>Было · {{ range(comparison.previousPeriod) }}<br>Сейчас · {{ range(insights.period) }}</p>
    <p v-if="!comparison.previousDrainerCount && !comparison.previousRestorerCount">За предыдущие семь дней записей нет.</p>
    <p v-if="!insights.summary.drainerCount && !insights.summary.restorerCount">За текущие семь дней записей нет.</p>
    <table v-if="comparison.drainerChange !== null" aria-label="Количество записей за две недели">
      <thead><tr><th>Записи</th><th>Было</th><th>Сейчас</th><th>Разница</th></tr></thead>
      <tbody>
        <tr><th scope="row">Забирает силы</th><td>{{ comparison.previousDrainerCount }}</td>
          <td>{{ insights.summary.drainerCount }}</td><td>{{ signed(comparison.drainerChange) }}</td></tr>
        <tr><th scope="row">Даёт силы</th><td>{{ comparison.previousRestorerCount }}</td>
          <td>{{ insights.summary.restorerCount }}</td><td>{{ signed(comparison.restorerChange) }}</td></tr>
      </tbody>
    </table>
  </details>
</template>

<script setup lang="ts">
import { computed } from "vue";
import type { EnergyInsights, EnergyPeriod } from "../api/types";
import { formatPeriod } from "../lib/format";

const props = defineProps<{ insights: EnergyInsights }>();
const comparison = computed(() => props.insights.comparison);
const range = (value: EnergyPeriod) => formatPeriod(new Date(value.startAt), new Date(value.endAt));
const signed = (n: number | null) => n === null ? "—" : n > 0 ? "+" + n : n;
</script>

<style scoped>
details { margin-top: 24px; border-top: 1px solid var(--line); }
summary { padding: 16px 0; color: var(--accent); font-weight: 600; }
p { font-size: 14px; color: var(--muted); }
table { width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; font-size: 14px; }
th, td { text-align: right; padding: 10px 3px; border-bottom: 1px solid var(--line); }
th:first-child { text-align: left; }
</style>
