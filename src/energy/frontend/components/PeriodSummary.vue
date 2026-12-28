<template>
  <section class="timeline" aria-labelledby="counts-title">
    <h2 id="counts-title">События по дням</h2>
    <div class="legend">
      <span><span class="dot drainer"></span>Забрали силы <b>{{ insights.summary.drainerCount }}</b></span>
      <span><span class="dot"></span>Дали силы <b>{{ insights.summary.restorerCount }}</b></span>
    </div>
    <div v-if="days.length" :class="['days', { dense: peak > 9 }]" role="group" aria-label="Количество записей за день">
      <button v-for="day in days" :key="day.date" type="button" class="day"
        :aria-label="weekday.format(new Date(day.date)) + ', ' + describe(day)" :aria-pressed="selected === day.date"
        @click="selected = selected === day.date ? null : day.date">
        <span class="bars" aria-hidden="true">
          <span v-if="!day.drainerCount && !day.restorerCount" class="gap">–</span>
          <template v-else>
            <span class="bar drainer" :style="height(day.drainerCount)" :data-count="day.drainerCount || null"></span>
            <span class="bar" :style="height(day.restorerCount)" :data-count="day.restorerCount || null"></span>
          </template>
        </span>
        <span>{{ weekday.format(new Date(day.date)) }}</span>
      </button>
    </div>
    <small aria-live="polite" class="day-detail">
      {{ selection ? describe(selection) : "Среднее влияние за неделю · " + average + "/5" }}
    </small>
    <button v-if="selection && (selection.drainerCount || selection.restorerCount)" class="link"
      @click="emit('day', selection.date)">Записи за этот день →</button>
  </section>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import type { DayCounts, EnergyInsights } from "../api/types";
import { formatDate, formatNumber } from "../lib/format";

const emit = defineEmits<{ day: [date: string] }>();
const props = defineProps<{ insights: EnergyInsights }>();
const selected = ref<string | null>(null);
const weekday = new Intl.DateTimeFormat("ru-RU", { timeZone: "UTC", weekday: "short" });
const days = computed(() => props.insights.days ?? []);
const selection = computed(() => days.value.find(day => day.date === selected.value));
const peak = computed(() => Math.max(1, ...days.value.flatMap(day => [day.drainerCount, day.restorerCount])));
const average = computed(() => formatNumber(props.insights.summary.averageImpact ?? 0));

function height(count: number) {
  return { height: (count / peak.value) * 100 + "%" };
}

function describe(day: DayCounts): string {
  const date = formatDate(new Date(day.date), { timeZone: "UTC", month: "long" });
  if (!day.drainerCount && !day.restorerCount) return date + " · нет записей";
  return date + " · забрали силы " + day.drainerCount + " · дали силы " + day.restorerCount;
}
</script>
