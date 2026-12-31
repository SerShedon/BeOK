<template>
  <EmptyState v-if="!items.length"
    :message="kind === 'drainer' ? 'Пока нет записей о потере энергии.' : 'Пока нет записей о восстановлении.'" />
  <div v-for="item in visible" :key="item.type" class="metric-item">
    <div>
      <strong><ExpandableText :text="item.type" :limit="50" /></strong>
      <small>
        {{ item.count }} {{ pluralizeOccurrences(item.count) }}
        <template v-if="kind === 'restorer'"> · усилия {{ formatNumber(item.averageEffort) }}/5</template>
        <span v-if="quickWins?.some(win => win.type === item.type)" class="easy"> · Легко повторить</span>
      </small>
      <button v-if="item.eventIds?.length" class="link" :aria-label="'К записям по фактору «' + item.type + '»'"
        @click="emit('factor', item.eventIds)">К записям <span aria-hidden="true">→</span></button>
    </div>
    <span class="impact"><small>Влияние</small>{{ formatNumber(item.averageImpact) }}/5</span>
  </div>
  <button v-if="items.length > 3" class="link" :aria-expanded="expanded" @click="expanded = !expanded">
    {{ expanded ? "Свернуть список" : "Показать все (" + items.length + ")" }}
  </button>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import ExpandableText from "./ExpandableText.vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyPattern, EnergyEventKind } from "../api/types";
import { formatNumber, pluralizeOccurrences } from "../lib/format";

const emit = defineEmits<{ factor: [ids: string[]] }>();
const props = defineProps<{ items: EnergyPattern[]; kind: EnergyEventKind; quickWins?: EnergyPattern[] }>();
const expanded = ref(false);
const visible = computed(() => expanded.value ? props.items : props.items.slice(0, 3));
</script>
