<template>
  <div class="steps">
    <small>Отметьте, что сделали сегодня. Завтра список начнётся заново.</small>
    <template v-for="group in groups" :key="group.title">
      <h3 v-if="group.steps.some(s => !hidden.includes(s.key))">{{ group.title }}</h3>
      <template v-for="step in group.steps" :key="step.key">
        <label v-if="!hidden.includes(step.key)">
          <input type="checkbox" :disabled="busy" :checked="done.includes(step.key)"
            @change="toggle(step.key, $event)">
          <span>{{ step.title }}</span>
        </label>
      </template>
    </template>
    <p v-if="error" role="alert">{{ error }}</p>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import type { RecoveryPlan } from "../api/types";
import { useRecoveryStore } from "../stores/recovery";

const { plan } = defineProps<{ plan: RecoveryPlan }>();
const store = useRecoveryStore();
const groups = computed(() => [
  { title: "Приоритеты", steps: plan.priorities.map(title => ({ key: "p:" + title, title })) },
  { title: "Восстановление", steps: plan.practices.map(title => ({ key: "r:" + title, title })) },
]);
const keys = computed(() => groups.value.flatMap(g => g.steps.map(s => s.key)));
const day = computed(() => plan.log.days.find(d => d.date === plan.today));
const done = computed(() => day.value?.done.filter(k => keys.value.includes(k)) ?? []);
const hidden = computed(() => day.value?.hidden.filter(k => keys.value.includes(k)) ?? []);
const busy = ref(false);
const error = ref("");
async function save(completed: string[], omitted: string[]) {
  if (busy.value) return;
  busy.value = true;
  error.value = "";
  try {
    await store.setDay(plan, completed, omitted);
  } catch (e) { error.value = (e as Error).message; }
  finally { busy.value = false; }
}
async function toggle(key: string, event: Event) {
  const input = event.target as HTMLInputElement;
  const next = input.checked ? [...done.value, key] : done.value.filter(k => k !== key);
  await save(next, hidden.value);
  input.checked = done.value.includes(key);
}
</script>

<style scoped>
.steps { margin: 20px 0; overflow-wrap: anywhere; }
label { display: flex; align-items: center; gap: 12px; min-height: 44px; cursor: pointer; }
input[type=checkbox] { width: 20px; height: 20px; flex: none; accent-color: var(--accent); }
input:checked + span { color: var(--muted); text-decoration: line-through; }
</style>
