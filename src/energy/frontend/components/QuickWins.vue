<template>
  <div class="quick-win-content">
    <EmptyState
      v-if="quickWins.length === 0"
      message="Здесь появятся способы вернуть силы без больших усилий."
    />
    <div v-for="item in quickWins.slice(0, 3)" :key="item.type" class="quick-win-item">
      <strong :title="`Повторять: ${item.type}`">Повторять: <ExpandableText :text="item.type" :limit="50" /></strong>
      <span>
        эффект {{ formatNumber(item.averageImpact) }}/5 · усилия {{ formatNumber(item.averageEffort) }}/5
      </span>
    </div>
  </div>
</template>

<script setup lang="ts">
import ExpandableText from "./ExpandableText.vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyPattern } from "../api/types";
import { formatNumber } from "../lib/format";

defineProps<{ quickWins: EnergyPattern[] }>();
</script>
