<template>
  <div class="journal-list">
    <div v-if="utcDay" class="row">
      <strong>{{ formatDate(new Date(utcDay), { month: "long", year: "numeric", timeZone: "UTC" }) }} · UTC</strong>
      <button class="link" @click="utcDay = ''">Все даты</button>
    </div>
    <div v-if="!today && (energy.events.length || filtered)" class="filters">
      <input v-model="query" type="search" aria-label="Поиск по журналу" placeholder="Название или контекст">
      <select v-model="kind" aria-label="Влияние на энергию">
        <option value="">Все события</option>
        <option v-for="(label, value) in kindLabels" :key="value" :value="value">{{ label }}</option>
      </select>
      <div v-if="filtered" class="row results">
        <small role="status">Найдено · {{ sortedEvents.length }}</small>
        <button class="link" @click="reset">Сбросить фильтры</button>
      </div>
    </div>
    <EmptyState v-if="filtered && !visibleEvents.length" message="По этим условиям записей нет." />
    <EmptyState v-else-if="!visibleEvents.length"
      :message="today ? 'Сегодня пока нет записей. Добавьте событие, которое повлияло на ваши силы.' : 'Здесь появятся ваши записи.'" />
    <article v-for="event in visibleEvents" :key="event.id" class="journal-item">
      <span class="symbol" :class="event.kind" aria-hidden="true">{{ event.kind === "restorer" ? "↗" : "↘" }}</span>
      <div class="journal-main">
        <strong><ExpandableText :text="event.type" :limit="50" /></strong>
        <small><ExpandableText :text="event.context" /> · {{ kindLabels[event.kind] }} · {{ event.impact }}/5
          <template v-if="!today && hasEffort(event)"> · Усилия {{ event.effort }}/5</template>
        </small>
      </div>
      <div class="journal-end">
        <time :datetime="event.createdAt">{{ dateMeta(event.createdAt) }}</time>
        <button v-if="!today" class="repeat" :aria-label="'Изменить запись «' + event.type + '»'"
          @click="emit('edit', event)">Изменить</button>
        <button v-if="!today" class="repeat" :aria-label="'Повторить запись «' + event.type + '»'"
          @click="emit('repeat', event)">Повторить</button>
        <button v-if="!today" :disabled="deletingId !== null" :aria-label="'Удалить запись «' + event.type + '»'"
          @click="remove(event)">Удалить</button>
      </div>
    </article>
    <button v-if="!today && sortedEvents.length > limit" class="link" @click="limit += 12">Показать ещё</button>
    <p role="status" class="form-status">{{ status }}</p>
  </div>
</template>

<script setup lang="ts">
import ExpandableText from "./ExpandableText.vue";
import { computed, ref, watch } from "vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyEvent, EnergyEventKind } from "../api/types";
import { useEnergyStore } from "../stores/energy";
import { journalEntries } from "../lib/day";
import { formatDate } from "../lib/format";

const emit = defineEmits<{ repeat: [event: EnergyEvent]; edit: [event: EnergyEvent] }>();
const energy = useEnergyStore();
const props = defineProps<{ today?: Date }>();
const limit = ref(12);
const deletingId = ref<string | null>(null);
const status = ref("");

const kindLabels: Record<EnergyEventKind, string> = {
  drainer: "Забирает силы",
  restorer: "Даёт силы",
};

const utcDay = defineModel<string>("utcDay", { required: true });
const query = ref("");
const kind = ref<EnergyEventKind | "">("");
const term = computed(() => query.value.trim().toLowerCase());
const filtered = computed(() => Boolean(utcDay.value || term.value || kind.value));
const entries = computed(() => journalEntries(energy.events, props.today));
const sortedEvents = computed(() => entries.value.filter(event =>
  (!utcDay.value || (Number.isFinite(Date.parse(event.createdAt)) && new Date(event.createdAt).toISOString().startsWith(utcDay.value))) &&
  (!kind.value || event.kind === kind.value) &&
  (!term.value || event.type.toLowerCase().includes(term.value) || event.context.toLowerCase().includes(term.value))
));

watch([term, kind, utcDay], () => { limit.value = 12; });

function reset() {
  utcDay.value = "";
  query.value = "";
  kind.value = "";
}

const visibleEvents = computed(() => sortedEvents.value.slice(0, props.today ? 3 : limit.value));

function hasEffort(event: EnergyEvent): boolean {
  return event.kind === "restorer" && event.effort != null && Number.isFinite(Number(event.effort));
}

function dateMeta(createdAt: string): string {
  const date = new Date(createdAt);
  if (utcDay.value) return date.toLocaleTimeString("ru-RU", { hour: "2-digit", minute: "2-digit", timeZone: "UTC" });
  if (props.today) return date.toLocaleTimeString("ru-RU", { hour: "2-digit", minute: "2-digit" });
  return Number.isNaN(date.getTime())
    ? "Дата не указана"
    : formatDate(date, { hour: "2-digit", minute: "2-digit" });
}

async function remove(event: EnergyEvent) {
  try {
    deletingId.value = event.id;
    await energy.removeEvent(event.id);
  } catch (error) {
    status.value = (error as Error)?.message || "Не удалось удалить запись.";
    window.setTimeout(() => {
      if (status.value) status.value = "";
    }, 3500);
  } finally {
    deletingId.value = null;
  }
}
</script>
<style scoped>
.journal-end button.repeat { color: var(--accent); display: block; margin-left: auto; }
.filters { display: grid; grid-template-columns: minmax(0, 1fr) 190px; gap: 4px 12px; margin: 12px 0; }
.filters input, .filters select { min-width: 0; }
.results { grid-column: 1 / -1; }
@media (max-width: 540px) { .filters { grid-template-columns: 1fr; } }
</style>
