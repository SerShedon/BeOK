<template>
  <section class="actions-section" aria-labelledby="checkin-title">
    <div class="section-heading">
      <div>
        <p class="section-index">05 / ежедневный ритм</p>
        <h2 id="checkin-title">Ежедневный check-in</h2>
        <p class="section-copy">
          Короткая отметка состояния адаптирует план на день. Адаптация не увеличивает нагрузку, а при перегрузе упрощает фокус.
        </p>
      </div>
    </div>

    <article class="panel log-panel">
      <form class="event-form" @submit.prevent="submit">
        <div class="range-field">
          <div class="range-label">
            <label for="checkin-energy">Энергия сегодня</label>
            <output for="checkin-energy">{{ energy }}/5</output>
          </div>
          <input id="checkin-energy" v-model.number="energy" name="energy" type="range" min="1" max="5" />
        </div>

        <div class="range-field">
          <div class="range-label">
            <label for="checkin-stress">Стресс сегодня</label>
            <output for="checkin-stress">{{ stress }}/5</output>
          </div>
          <input id="checkin-stress" v-model.number="stress" name="stress" type="range" min="1" max="5" />
        </div>

        <div class="field">
          <label for="checkin-progress">Прогресс по фокусу</label>
          <select id="checkin-progress" v-model="progress" name="progress">
            <option value="on-track">В ритме</option>
            <option value="partial">Частично выполнено</option>
            <option value="off-track">Срыв из-за перегруза</option>
          </select>
        </div>

        <div class="field checkbox-field">
          <label>
            <input v-model="overload" type="checkbox" name="overload" />
            Было ощущение перегруза
          </label>
        </div>

        <button class="primary-button" type="submit" :disabled="busy">Завершить check-in</button>
        <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
      </form>
    </article>
  </section>
</template>

<script setup lang="ts">
import { ref } from "vue";
import type { CheckInProgress } from "../api/types";
import { useRecoveryStore } from "../stores/recovery";

const recovery = useRecoveryStore();

const energy = ref(3);
const stress = ref(3);
const progress = ref<CheckInProgress>("on-track");
const overload = ref(false);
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
  if (!recovery.plan) {
    showStatus("Сначала сохраните цель восстановления и фокус-план.");
    return;
  }

  busy.value = true;
  try {
    await recovery.submitCheckIn({
      energy: Number(energy.value),
      stress: Number(stress.value),
      progress: progress.value,
      overload: overload.value,
    });
    showStatus("Check-in завершен. Дневной план адаптирован без увеличения нагрузки.");
  } catch (error) {
    showStatus((error as Error)?.message || "Не удалось сохранить check-in.");
  } finally {
    busy.value = false;
  }
}
</script>
