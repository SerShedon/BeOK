<template>
  <div class="week-overview">
    <section v-if="primary" class="suggestion" aria-labelledby="suggestion-title">
      <small>Идея на следующую неделю</small>
      <h2 id="suggestion-title">
        <ExpandableText :key="primary.title" :text="primary.title" :limit="64" />
      </h2>
      <p>{{ primary.detail }}</p>
      <small>{{ primary.effect }} · {{ primary.difficulty }}</small>
      <ActionFeedback :key="primary.actionKey" :action="primary" />
    </section>
    <PeriodSummary :insights="insights" @day="emit('day', $event)" />
  </div>

  <details v-if="insights.actions.length > 1" class="other-actions">
    <summary>Другие идеи на неделю ({{ insights.actions.length - 1 }})</summary>
    <ActionsList :actions="insights.actions.slice(1)" />
  </details>

  <WeeklyHighlights v-if="insights.leaders" :leaders="insights.leaders" @factor="emit('factor', $event)" />
  <section class="insights-section" aria-labelledby="insights-title">
    <h2 id="insights-title">Что влияет на вашу энергию</h2>
    <div class="insights-grid">
      <article class="insight-panel">
        <h3><span class="drainer dot"></span>Что забирает силы</h3>
        <MetricList @factor="emit('factor', $event)" :items="insights.drainers" kind="drainer" />
      </article>
      <article class="insight-panel">
        <h3><span class="dot"></span>Что даёт силы</h3>
        <MetricList @factor="emit('factor', $event)" :items="insights.restorers" kind="restorer" :quick-wins="insights.quickWins" />
      </article>
    </div>
  </section>
</template>

<script setup lang="ts">
import { computed } from "vue";
import ActionFeedback from "./ActionFeedback.vue";
import ActionsList from "./ActionsList.vue";
import ExpandableText from "./ExpandableText.vue";
import WeeklyHighlights from "./WeeklyHighlights.vue";
import MetricList from "./MetricList.vue";
import PeriodSummary from "./PeriodSummary.vue";
import type { EnergyInsights } from "../api/types";

const emit = defineEmits<{ day: [date: string]; factor: [ids:string[]] }>();
const props = defineProps<{ insights: EnergyInsights }>();
const primary = computed(() => props.insights.actions[0]);
</script>
