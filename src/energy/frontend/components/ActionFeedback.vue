<template>
  <details ref="panel" class="feedback">
    <summary>{{ action.rating ? "Ваша оценка · " + options[action.rating] : "Оценить идею" }}</summary>
    <div role="group" :aria-label="'Оценка идеи ' + action.title">
      <p>Что изменилось, когда вы попробовали?</p>
      <button v-for="(label, value) in options" :key="value" :disabled="busy"
        :aria-pressed="action.rating === value" @click="save(value)">{{ label }}</button>
      <button v-if="action.rating" :disabled="busy" @click="save(null)">Убрать оценку</button>
    </div>
    <small v-if="busy" role="status">Сохраняем…</small>
    <small v-if="error" role="alert">{{ error }}</small>
  </details>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import type { ActionRating, EnergyAction } from "../api/types";
import { useEnergyStore } from "../stores/energy";

const props = defineProps<{ action: EnergyAction }>();
const store = useEnergyStore();
const options = { helped: "Помогло", neutral: "Без изменений", worse: "Стало хуже" } as const;
const panel = ref<HTMLDetailsElement>();
const error = ref("");
const busy = computed(() => store.pendingRatings.has(props.action.actionKey));

async function save(rating: ActionRating | null) {
  error.value = "";
  try {
    await store.setRating(props.action.actionKey, rating);
    if (panel.value) {
      panel.value.open = false;
      panel.value.querySelector("summary")?.focus({ preventScroll: true });
    }
  } catch (e) {
    error.value = (e as Error).message;
  }
}
</script>

<style scoped>
.feedback { margin-top: 8px; font-size: 14px; }
.feedback summary { color: var(--accent); font-weight: 600; list-style: none; padding: 10px 0; }
.feedback summary::after { content: " ＋"; margin: 0; }
.feedback[open] summary::after { content: " −"; }
.feedback p { margin: 0 0 6px; }
button { background: var(--surface); border: 1px solid var(--muted); border-radius: 18px; padding: 9px 12px; margin: 3px 6px 3px 0; }
button[aria-pressed="true"] { background: var(--accent); color: white; }
</style>
