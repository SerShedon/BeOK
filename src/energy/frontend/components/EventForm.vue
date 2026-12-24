<template>
  <div>
    <div class="segmented-control" role="group" aria-label="Тип события">
      <button
        class="segment"
        :class="{ 'is-active': kind === 'drainer' }"
        type="button"
        :aria-pressed="kind === 'drainer'"
        data-kind="drainer"
        @click="kind = 'drainer'"
      >
        Потеря энергии
      </button>
      <button
        class="segment"
        :class="{ 'is-active': kind === 'restorer' }"
        type="button"
        :aria-pressed="kind === 'restorer'"
        data-kind="restorer"
        @click="kind = 'restorer'"
      >
        Восстанавливает
      </button>
    </div>

    <form class="event-form" @submit.prevent="submit">
      <div class="field">
        <label for="event-type">Что произошло</label>
        <input
          id="event-type"
          v-model="type"
          name="type"
          type="text"
          :list="'event-types'"
          placeholder="Например, созвон без паузы"
          autocomplete="off"
          :disabled="busy"
          required
          ref="typeInput"
        />
        <datalist id="event-types">
          <option v-for="suggestion in typeSuggestions[kind]" :key="suggestion" :value="suggestion" />
        </datalist>
      </div>

      <div class="field">
        <label for="event-context">Контекст</label>
        <textarea
          id="event-context"
          v-model="context"
          name="context"
          rows="3"
          placeholder="Где, с кем или после чего это случилось?"
          :disabled="busy"
          required
        ></textarea>
      </div>

      <div class="range-field">
        <div class="range-label">
          <label for="event-impact">Субъективное влияние</label>
          <output for="event-impact">{{ impact }} / 5</output>
        </div>
        <input id="event-impact" v-model.number="impact" name="impact" type="range" min="1" max="5" :disabled="busy" />
        <div class="range-scale" aria-hidden="true"><span>почти не заметно</span><span>очень сильно</span></div>
      </div>

      <div class="range-field" :hidden="kind !== 'restorer'">
        <div class="range-label">
          <label for="event-effort">Стоимость повторения</label>
          <output for="event-effort">{{ effort }} / 5</output>
        </div>
        <input
          id="event-effort"
          v-model.number="effort"
          name="effort"
          type="range"
          min="1"
          max="5"
          :disabled="busy || kind !== 'restorer'"
        />
        <div class="range-scale" aria-hidden="true"><span>легко встроить</span><span>требует усилий</span></div>
      </div>

      <button class="primary-button" type="submit" :disabled="busy">
        {{ kind === "restorer" ? "Сохранить восстановитель" : "Сохранить потерю энергии" }}
      </button>
      <p class="form-note">
        {{
          kind === "restorer"
            ? "Стоимость помогает заметить восстановители, которые легко повторять."
            : "Интенсивность — это ваша субъективная оценка, а не диагноз."
        }}
      </p>
      <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
    </form>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import type { EnergyEventKind } from "../api/types";
import { useEnergyStore } from "../stores/energy";

const typeSuggestions: Record<EnergyEventKind, string[]> = {
  drainer: [
    "Созвон без паузы",
    "Сложная задача",
    "Конфликт или напряженный разговор",
    "Перегрузка уведомлениями",
    "Дорога",
  ],
  restorer: [
    "Прогулка",
    "Пауза без экрана",
    "Разговор с близким",
    "Музыка",
    "Сон или тихий отдых",
  ],
};

const energy = useEnergyStore();

const kind = ref<EnergyEventKind>("drainer");
const type = ref("");
const context = ref("");
const impact = ref(3);
const effort = ref(2);
const busy = ref(false);
const status = ref("");
const typeInput = ref<HTMLInputElement | null>(null);

let statusTimer: number | undefined;
function showStatus(message: string) {
  status.value = message;
  window.clearTimeout(statusTimer);
  statusTimer = window.setTimeout(() => {
    if (status.value === message) status.value = "";
  }, 3500);
}

async function submit() {
  if (busy.value) return;
  const trimmedType = type.value.trim();
  const trimmedContext = context.value.trim();
  if (!trimmedType || !trimmedContext) return;

  try {
    busy.value = true;
    await energy.addEvent({
      kind: kind.value,
      type: trimmedType,
      context: trimmedContext,
      impact: Number(impact.value),
      effort: kind.value === "restorer" ? Number(effort.value) : null,
    });
    type.value = "";
    context.value = "";
    impact.value = 3;
    effort.value = 2;
    showStatus("Запись сохранена на сервере");
    typeInput.value?.focus();
  } catch (error) {
    showStatus((error as Error)?.message || "Не удалось сохранить запись.");
  } finally {
    busy.value = false;
  }
}
</script>
