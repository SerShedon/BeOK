<template>
  <div class="steps">
    <div v-if="choosing" class="picker">
      <fieldset>
        <legend>Что оставить на сегодня?</legend>
        <p>Снимите галочки с лишних шагов. Выполненные шаги сохранятся.</p>
        <div v-for="group in groups" :key="group.title">
          <strong>{{ group.title }}</strong>
          <label v-for="step in group.steps" :key="step.key">
            <input v-model="keep" type="checkbox" :value="step.key" :disabled="busy || done.includes(step.key)">
            {{ step.title }}
          </label>
        </div>
      </fieldset>
      <p v-if="!keep.length">Оставьте хотя бы один шаг.</p>
      <div class="row">
        <button class="primary-button" :disabled="busy || !keep.length"
          @click="save(done, keys.filter(key => !keep.includes(key)))">Сохранить на сегодня</button>
        <button class="link" :disabled="busy" @click="choosing = false">Отмена</button>
      </div>
    </div>
    <template v-else>
      <div v-if="hidden.length" class="row">
        <small>Упрощено до конца дня</small>
        <button class="link" :disabled="busy" @click="choose">Изменить выбор</button>
        <button class="link" :disabled="busy" @click="save(done, [])">Вернуть все шаги</button>
      </div>
      <div v-else-if="canLoad && plan.dailyAdjustment?.suggestSimplification && dismissed !== plan.dailyAdjustment.checkInAt" class="row">
        <button class="link" :disabled="busy" @click="choose">Упростить план на сегодня</button>
        <button class="link" @click="dismissed = plan.dailyAdjustment.checkInAt">Оставить как есть</button>
      </div>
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
    </template>
    <p v-if="error" role="alert">{{ error }}</p>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import type { RecoveryPlan } from "../api/types";
import { useRecoveryStore } from "../stores/recovery";

const { plan } = defineProps<{ plan: RecoveryPlan; canLoad:boolean }>();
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
const choosing = ref(false);
const dismissed = ref("");
const keep = ref<string[]>([]);
function choose() {
  keep.value = keys.value.filter(k => !hidden.value.includes(k));
  choosing.value = true;
}
const error = ref("");
async function save(completed: string[], omitted: string[]) {
  if (busy.value) return;
  busy.value = true;
  error.value = "";
  try {
    await store.setDay(plan, completed, omitted);
    choosing.value = false;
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
fieldset { min-width: 0; border: 0; padding: 0; }
legend { font-weight: 700; }
.picker { border: 1px solid var(--line); border-radius: 16px; padding: 16px; }
.row { flex-wrap: wrap; margin: 12px 0; }
.steps { margin: 20px 0; overflow-wrap: anywhere; }
label { display: flex; align-items: center; gap: 12px; min-height: 44px; cursor: pointer; }
input[type=checkbox] { width: 20px; height: 20px; flex: none; accent-color: var(--accent); }
input:checked + span { color: var(--muted); text-decoration: line-through; }
</style>
