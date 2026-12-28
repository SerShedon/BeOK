<template>
  <section>
    <h2>История планов</h2>
    <p v-if="error" role="alert">{{ error }} <button class="link" @click="load">Повторить</button></p>
    <p v-else-if="!items">Загружаем историю…</p>
    <p v-else-if="!items.length">Здесь появятся завершённые и заменённые планы.</p>
    <details v-for="{ plan, endedOn, reason, checkIns } in items" :key="plan.id">
      <summary>{{ plan.goal.text }} · {{ labels[reason] }} · {{ endedOn.split("-").reverse().join(".") }}</summary>
      <p>{{ plan.goal.criteria }}</p>
      <p>Приоритеты · {{ plan.priorities.join(", ") }}</p>
      <p>Восстановление · {{ plan.practices.join(", ") }}</p>
      <PlanLog :plan="plan" />
      <button class="link" @click="emit('resume', plan)">Продолжить с изменениями</button>
      <RecoveryHistory v-if="checkIns.length" :entries="checkIns" :id="plan.id" />
      <p v-else>Отметок состояния не было.</p>
    </details>
  </section>
</template>

<script setup lang="ts">
import PlanLog from "./PlanLog.vue";
import { onMounted, ref } from "vue";
import { planHistory } from "../api/client";
import type { ArchivedPlan, RecoveryPlan } from "../api/types";
import RecoveryHistory from "./RecoveryHistory.vue";

const emit = defineEmits<{ resume: [plan: RecoveryPlan] }>();
const labels = { finished: "Завершён", expired: "Срок истёк", replaced: "Заменён" };
const items = ref<ArchivedPlan[]>();
const error = ref("");
async function load() {
  error.value = "";
  try { items.value = await planHistory() ?? []; }
  catch (e) { error.value = (e as Error).message; }
}
onMounted(load);
</script>

<style scoped>
section { margin-top: 32px; padding-top: 20px; border-top: 1px solid var(--line); overflow-wrap: anywhere; }
summary { padding: 16px 0; color: var(--accent); font-weight: 600; }
</style>
