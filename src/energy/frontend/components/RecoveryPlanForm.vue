<template>
  <article class="panel log-panel">
    <div class="panel-heading">
      <div>
        <p class="panel-index">План</p>
        <h2>Конструктор цели</h2>
      </div>
    </div>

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
        <label for="goal-horizon">Горизонт (дней)</label>
        <input id="goal-horizon" v-model.number="horizonDays" name="goalHorizon" type="number" min="3" max="21" required />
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

      <button class="primary-button" type="submit" :disabled="busy">Сохранить recovery-план</button>
      <p class="form-note">{{ scopeWarning }}</p>
      <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
    </form>
  </article>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { useRecoveryStore } from "../stores/recovery";
import { parseMultilineList } from "../lib/format";

const recovery = useRecoveryStore();

const goalText = ref("");
const horizonDays = ref(7);
const criteriaText = ref("");
const priorities = ref("");
const practices = ref("");
const scopeWarning = ref("");
const status = ref("");

let statusTimer: number | undefined;
function showStatus(message: string) {
  status.value = message;
  window.clearTimeout(statusTimer);
  statusTimer = window.setTimeout(() => {
    if (status.value === message) status.value = "";
  }, 4000);
}

const busy = ref(false);

async function submit() {
  if (busy.value) return;
  scopeWarning.value = "";
  busy.value = true;
  try {
    await recovery.savePlan({
      goalText: goalText.value,
      horizonDays: Number(horizonDays.value),
      criteriaText: criteriaText.value,
      priorities: parseMultilineList(priorities.value),
      practices: parseMultilineList(practices.value),
    });
    showStatus("Цель и фокус-план сохранены.");
  } catch (error) {
    const message = (error as Error)?.message || "Не удалось сохранить план.";
    scopeWarning.value = message;
    showStatus(message);
  } finally {
    busy.value = false;
  }
}
</script>
