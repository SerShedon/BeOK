<template>
  <div class="summary-strip" aria-live="polite">
    <div class="summary-item">
      <strong>{{ drainerCount }}</strong>
      <span>потерь энергии</span>
    </div>
    <div class="summary-item">
      <strong>{{ restorerCount }}</strong>
      <span>восстановителей</span>
    </div>
    <div class="summary-item accent-summary">
      <strong>{{ averageImpact }}</strong>
      <span>среднее влияние</span>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import type { EnergyInsights } from "../api/types";
import { formatNumber } from "../lib/format";

const props = defineProps<{ insights: EnergyInsights | null }>();

const drainerCount = computed(() => String(props.insights?.summary.drainerCount ?? 0));
const restorerCount = computed(() => String(props.insights?.summary.restorerCount ?? 0));
const averageImpact = computed(() => {
  const average = props.insights?.summary.averageImpact;
  return average == null ? "—" : `${formatNumber(average)}/5`;
});
</script>
