<template>
  <div class="quick-win-content">
    <EmptyState
      v-if="quickWins.length === 0"
      message="Появится, когда восстановитель будет давать сильный эффект при небольшой стоимости повторения."
    />
    <div v-for="item in quickWins.slice(0, 3)" :key="item.type" class="quick-win-item">
      <strong :title="`Повторять: ${item.type}`">Повторять: {{ item.type }}</strong>
      <span>
        эффект {{ formatNumber(item.averageImpact) }}/5 · стоимость {{ formatNumber(item.averageEffort) }}/5
      </span>
    </div>
  </div>
</template>

<script setup lang="ts">
import EmptyState from "./EmptyState.vue";
import type { EnergyPattern } from "../api/types";
import { formatNumber } from "../lib/format";

defineProps<{ quickWins: EnergyPattern[] }>();
</script>
