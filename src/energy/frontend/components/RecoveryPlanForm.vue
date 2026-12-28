<template>
  <form class="event-form" @submit.prevent="submit">
    <div class="field">
      <label for="goal-text">Цель восстановления</label>
      <input
        id="goal-text"
        v-model="goalText"
        name="goalText"
        type="text"
        placeholder="Например, уменьшить вечернее истощение"
        autocomplete="off"
        required
      />
    </div>

    <div class="field">
      <label for="goal-horizon">Срок в днях (3–21)</label>
      <input id="goal-horizon" :disabled="editing" v-model.number="horizonDays" name="goalHorizon" type="number" min="3" max="21" required />
    </div>

    <div class="field">
      <label for="goal-criteria">Критерий прогресса</label>
      <input
        id="goal-criteria"
        v-model="criteriaText"
        name="goalCriteria"
        type="text"
        placeholder="Например, 4 из 7 дней заканчиваю работу без перегруза"
        autocomplete="off"
        required
      />
    </div>

    <div class="field">
      <label for="focus-priorities">Приоритеты недели (до 3, по одному на строку)</label>
      <textarea
        id="focus-priorities"
        v-model="priorities"
        name="priorities"
        rows="3"
        placeholder="1 важная рабочая задача&#10;Буфер между встречами"
        required
      ></textarea>
    </div>

    <div class="field">
      <label for="recovery-practices">Короткие практики (до 3, по одной на строку)</label>
      <textarea
        id="recovery-practices"
        v-model="practices"
        name="practices"
        rows="3"
        placeholder="10 минут прогулки&#10;2 паузы без экрана"
        required
      ></textarea>
    </div>

    <button class="primary-button" type="submit" :disabled="busy">Сохранить план</button>
    <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
  </form>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { useRecoveryStore } from "../stores/recovery";
import { parseMultilineList } from "../lib/format";

const emit = defineEmits<{ saved: [] }>();
const recovery = useRecoveryStore();

const { source, editing } = defineProps<{ editing?: boolean; source?: import("../api/types").RecoveryPlan }>();
const goalText = ref(source?.goal.text ?? "");
const horizonDays = ref(source?.goal.horizonDays ?? 7);
const criteriaText = ref(source?.goal.criteria ?? "");
const priorities = ref(source?.priorities.join("\n") ?? "");
const practices = ref(source?.practices.join("\n") ?? "");
const status = ref("");

const busy = ref(false);

async function submit() {
  if (busy.value) return;
  status.value = "";
  busy.value = true;
  try {
    await recovery.savePlan({
      goalText: goalText.value,
      horizonDays: Number(horizonDays.value),
      criteriaText: criteriaText.value,
      priorities: parseMultilineList(priorities.value),
      practices: parseMultilineList(practices.value),
    }, editing ? source?.id : undefined);
    emit("saved");
  } catch (error) {
    const message = (error as Error)?.message || "Не удалось сохранить план.";
    status.value = message;
  } finally {
    busy.value = false;
  }
}
</script>
