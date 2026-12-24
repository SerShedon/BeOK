<template>
  <div class="metric-list">
    <EmptyState
      v-if="items.length === 0"
      :message="kind === 'drainer' ? 'Пока нет записей о потере энергии.' : 'Пока нет записей о восстановлении.'"
    />
    <div v-for="item in items.slice(0, 4)" :key="item.type" class="metric-item">
      <span class="metric-name" :title="item.type"><ExpandableText :text="item.type" :limit="50" /></span>
      <span class="metric-count">{{ item.count }} {{ pluralizeOccurrences(item.count) }}</span>
      <div class="metric-bar">
        <span :style="barWidth(item.averageImpact)"></span>
      </div>
      <span class="metric-detail">{{ detailText(item) }}</span>
    </div>
  </div>
</template>

<script setup lang="ts">
import ExpandableText from "./ExpandableText.vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyPattern, EnergyEventKind } from "../api/types";
import { formatNumber, pluralizeOccurrences } from "../lib/format";

const props = defineProps<{ items: EnergyPattern[]; kind: EnergyEventKind }>();

function barWidth(averageImpact: number): Record<string, string> {
  const width = Math.max(8, Math.min(100, (averageImpact / 5) * 100));
  return { width: `${width}%` };
}

function detailText(item: EnergyPattern): string {
  let text = `Среднее влияние: ${formatNumber(item.averageImpact)}/5`;
  if (props.kind === "restorer" && item.averageEffort > 0) {
    text += ` · усилия: ${formatNumber(item.averageEffort)}/5`;
  }
  return text;
}
</script>
