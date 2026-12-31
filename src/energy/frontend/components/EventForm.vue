<template>
  <div>
    <EventTemplates v-if="!editing" :key="version" @apply="applyTemplate" />
    <div class="segmented-control" role="group" aria-label="Тип события">
      <button
        class="segment"
        :class="{ 'is-active': kind === 'drainer' }"
        type="button"
        :aria-pressed="kind === 'drainer'"
        data-kind="drainer"
        @click="kind = 'drainer'"
      >
        Забирает силы
      </button>
      <button
        class="segment"
        :class="{ 'is-active': kind === 'restorer' }"
        type="button"
        :aria-pressed="kind === 'restorer'"
        data-kind="restorer"
        @click="kind = 'restorer'"
      >
        Даёт силы
      </button>
    </div>

    <form class="event-form" @submit.prevent="submit(false)">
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
          <label for="event-impact">Насколько сильно?</label>
          <output for="event-impact">{{ impact }} / 5</output>
        </div>
        <input id="event-impact" v-model.number="impact" name="impact" type="range" min="1" max="5" :disabled="busy" />
        <div class="range-scale" aria-hidden="true"><span>почти не заметно</span><span>очень сильно</span></div>
      </div>

      <div class="range-field" :hidden="kind !== 'restorer'">
        <div class="range-label">
          <label for="event-effort">Насколько трудно повторить?</label>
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

      <label class="event-mood">Как изменилось настроение?
        <select v-model="moodImpact" :disabled="busy">
          <option :value="null">Не оценивать</option>
          <option :value="-2">Заметно хуже (−2)</option>
          <option :value="-1">Чуть хуже (−1)</option>
          <option :value="0">Без изменений (0)</option>
          <option :value="1">Чуть лучше (+1)</option>
          <option :value="2">Заметно лучше (+2)</option>
        </select>
      </label>
      <div class="event-actions">
      <button class="primary-button" type="submit" :disabled="busy">
        {{ editing ? "Сохранить изменения" : "Сохранить событие" }}
      </button>
      <button type="button" class="link" :disabled="busy" @click="submit(true)">Сохранить как шаблон</button>
      </div>
      <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
    </form>
  </div>
</template>

<script setup lang="ts">
import EventTemplates from "./EventTemplates.vue";
import { send } from "../api/client";
import type { CreateEnergyEventPayload } from "../api/types";
import { ref } from "vue";
import type { EnergyEvent, EnergyEventKind } from "../api/types";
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

const emit = defineEmits<{ saved: [] }>();
const energy = useEnergyStore();

const { source, editing } = defineProps<{ source?: EnergyEvent; editing?: boolean }>();
const kind = ref<EnergyEventKind>(source?.kind ?? "drainer");
const type = ref(source?.type ?? "");
const context = ref(source?.context ?? "");
const moodImpact = ref<number | null>(editing ? source?.moodImpact ?? null : null);
const impact = ref(source?.impact ?? 3);
const effort = ref(source?.effort ?? 2);
const busy = ref(false);
const status = ref("");

const version = ref(0);
function applyTemplate(item: CreateEnergyEventPayload) {
  kind.value = item.kind;
  type.value = item.type;
  context.value = item.context;
  impact.value = item.impact;
  moodImpact.value = null;
  effort.value = item.effort ?? 2;
  status.value = "Шаблон подставлен. Проверьте данные перед сохранением.";
}

async function submit(template: boolean) {
  if (busy.value) return;
  status.value = "";
  const trimmedType = type.value.trim();
  const trimmedContext = context.value.trim();
  if (!trimmedType || !trimmedContext) {
    status.value = "Заполните событие и контекст.";
    return;
  }

  try {
    busy.value = true;
    const payload = {
      kind: kind.value,
      type: trimmedType,
      context: trimmedContext,
      impact: Number(impact.value),
      moodImpact: template ? undefined : moodImpact.value,
      effort: kind.value === "restorer" ? Number(effort.value) : null,
    };
    if (template) {
      await send("/api/event-templates", {method:"POST", body:JSON.stringify(payload)});
      version.value++;
      status.value = "Шаблон сохранён. Событие в дневнике не изменилось.";
      return;
    }
    if (editing && source) await energy.editEvent(source.id, payload);
    else await energy.addEvent(payload);
    type.value = "";
    context.value = "";
    impact.value = 3;
    effort.value = 2;
    emit("saved");
  } catch (error) {
    status.value = (error as Error)?.message || "Не удалось сохранить запись.";
  } finally {
    busy.value = false;
  }
}
</script>
<style scoped>
.event-mood { display:block; margin:18px 0; }
.event-actions { display:flex; flex-wrap:wrap; gap:12px 18px; margin:20px 0 8px; }
.event-actions button { flex:1 1 174px; min-height:44px; padding:12px; }
.event-actions .link { border-radius:24px; border:1px solid #557585; }
</style>
