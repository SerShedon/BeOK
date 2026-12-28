<template>
  <details v-if="plan.log.days.some(day => day.done.length)">
    <summary>Выполнено по дням</summary>
    <template v-for="day in plan.log.days" :key="day.date">
      <article v-if="day.done.length">
        <strong>{{ day.date.split("-").reverse().join(".") }}</strong>
        <ul><li v-for="step in day.done" :key="step">{{ step.slice(2) }}</li></ul>
      </article>
    </template>
  </details>
  <details v-if="plan.log.versions.length">
    <summary>Предыдущие версии · {{ plan.log.versions.length }}</summary>
    <article v-for="v in plan.log.versions" :key="v.changedAt">
      <small>До правки {{ new Date(v.changedAt).toLocaleString("ru-RU") }}</small>
      <strong>{{ v.goal }}</strong>
      <p>{{ v.criteria }}</p>
      <p>Приоритеты · {{ v.priorities.join(", ") }}</p>
      <p>Восстановление · {{ v.practices.join(", ") }}</p>
    </article>
  </details>
</template>
<script setup lang="ts">
import type { RecoveryPlan } from "../api/types";
defineProps<{ plan: RecoveryPlan }>();
</script>
<style scoped>
summary { color: var(--accent); padding: 12px 0; font-weight: 600; }
article { padding: 12px 0; border-top: 1px solid var(--line); overflow-wrap: anywhere; }
</style>
