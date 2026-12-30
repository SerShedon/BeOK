<template>
  <section class="effect-week" aria-labelledby="effect-week-title">
    <h2 id="effect-week-title">Эффекты за 7 дней</h2>
    <p>Сегодня показаны текущие эффекты, за прошлые дни — эффекты на момент последнего сохранения.</p>
    <div v-for="({ day, effects }, index) in days" :key="day" class="effect-day">
      <time :datetime="day">{{ index === 0 ? "Сегодня" : date.format(new Date(day)) }}</time>
      <span v-if="!effects">Нет отметки</span>
      <span v-else-if="!effects.length">Без эффектов</span>
      <div v-else class="chips">
        <span v-for="key in effects" :key="key" :class="{ bad: isDebuff(key) }">
          {{ isDebuff(key) ? "−" : "+" }} {{ effectLabels[key] ?? key }}
        </span>
      </div>
    </div>
  </section>
</template>

<script setup lang="ts">
import type { Daily } from "./day";
import { effectLabels, isDebuff } from "./effectLabels";

defineProps<{ days: Daily["effectWeek"] }>();
const date = new Intl.DateTimeFormat("ru-RU", { day: "numeric", month: "short", timeZone: "UTC" });
</script>

<style scoped>
.effect-week { padding: 18px; border: 1px solid #39435c; border-radius: 18px; background: #151c30; color: #f4f6ff; }
h2 { margin: 0; font-size: 1.15rem; }
p, .effect-day { color: #c1cbe1; font-size: .9rem; }
.effect-day { display: grid; grid-template-columns: 5rem 1fr; align-items: baseline; padding: 10px 0; border-top: 1px solid #333d55; }
time { color: #eef2ff; font-weight: 600; }
.chips { display: flex; gap: 6px; flex-wrap: wrap; }
.chips span { padding: 4px 9px; border-radius: 12px; color: #88f3ca; background: #153a39; }
.chips .bad { color: #ffb3a8; background: #482633; }
</style>
