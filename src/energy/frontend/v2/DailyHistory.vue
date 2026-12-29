<template>
      <details v-if="history.length">
        <summary>История состояния · {{ history.length }}</summary>
        <article v-for="h in history" :key="h.day">
          <b>{{ h.day.split("-").reverse().join(".") }} · {{ h.experience }} XP</b>
          <p>{{ moods[h.mood ?? 0] }} · Энергия {{ h.energy ?? "—" }}/5</p>
          <small>Сон {{ measurement("sleep",h.sleep,h.sleepPlus) }} · Экран {{ measurement("screen",h.screen,h.screenPlus) }} · {{ measurement("steps",h.steps,h.stepsPlus) }}</small>
        </article>
      </details>
</template>
<script setup lang="ts">
import { measurement, type Daily } from "./day";
defineProps<{ history: Daily["history"]; moods: string[] }>();
</script>
