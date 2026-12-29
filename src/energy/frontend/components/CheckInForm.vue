<template>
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
      <label for="checkin-progress">Как продвигается план?</label>
      <select id="checkin-progress" v-model="progress" name="progress">
        <option value="on-track">В ритме</option>
        <option value="partial">Частично выполнено</option>
        <option value="off-track">Срыв из-за перегруза</option>
      </select>
    </div>

    <div v-if="progress !== 'off-track'" class="field checkbox-field">
      <label>
        <input v-model="overload" type="checkbox" name="overload" />
        Было ощущение перегруза
      </label>
    </div>

    <button class="primary-button" type="submit" :disabled="busy">Отметить состояние</button>
    <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
  </form>
</template>

<script setup lang="ts">
import { ref } from "vue";
import type { CheckInProgress } from "../api/types";
import { useRecoveryStore } from "../stores/recovery";

const emit = defineEmits<{ saved: [] }>();
const recovery = useRecoveryStore();
const planId = recovery.plan?.id;

const energy = ref(3);
const stress = ref(3);
const progress = ref<CheckInProgress>("on-track");
const overload = ref(false);
const status = ref("");

const busy = ref(false);

async function submit() {
  if (busy.value) return;
  status.value = "";
  if (!planId || planId !== recovery.plan?.id) {
    status.value = "План изменился. Откройте форму заново.";
    return;
  }

  busy.value = true;
  try {
    await recovery.submitCheckIn({
      planId,
      energy: Number(energy.value),
      stress: Number(stress.value),
      progress: progress.value,
      overload: overload.value,
    });
    emit("saved");
  } catch (error) {
    status.value = (error as Error)?.message || "Не удалось сохранить отметку.";
  } finally {
    busy.value = false;
  }
}
</script>
