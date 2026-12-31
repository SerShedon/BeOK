<template>
  <div class="journal-list">
    <div v-if="factorIds.length" class="row">
      <strong>Записи по фактору недели</strong>
      <button class="link" @click="reset">Все события</button>
    </div>
    <div v-if="localDay" class="row">
      <strong>{{ formatDate(new Date(localDay), { month: "long", year: "numeric", timeZone: "UTC" }) }} · {{ zone }}</strong>
      <button class="link" @click="localDay = ''">Все даты</button>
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
          <template v-if="event.moodImpact != null"> · Настроение {{ event.moodImpact > 0 ? "+" : "" }}{{ event.moodImpact }}</template>
          <template v-if="!today && hasEffort(event)"> · Усилия {{ event.effort }}/5</template>
        </small>
      </div>
      <div class="journal-end">
        <time :datetime="event.createdAt">{{ dateMeta(event.createdAt) }}</time>
        <button v-if="!today" class="link" :aria-expanded="expandedId === event.id"
          :aria-label="'Действия с записью «' + event.type + '»'"
          @click="expandedId = expandedId === event.id ? null : event.id">
          {{ expandedId === event.id ? "Свернуть" : "Действия" }}
        </button>
        <template v-if="!today && expandedId === event.id">
          <button class="repeat" :aria-label="'Изменить запись «' + event.type + '»'"
            @click="emit('edit', event)">Изменить</button>
          <button class="repeat" :aria-label="'Повторить запись «' + event.type + '»'"
            @click="emit('repeat', event)">Повторить</button>
          <button :disabled="deletingId !== null" :aria-label="'Удалить запись «' + event.type + '»'"
            @click="askRemoval(event)">Удалить</button>
        </template>
      </div>
    </article>
    <button v-if="!today && sortedEvents.length > limit" class="link" @click="limit += 12">Показать ещё</button>
    <dialog ref="confirmation" aria-labelledby="delete-title" aria-describedby="delete-event"
      @cancel="deletingId && $event.preventDefault()">
      <h2 id="delete-title">Удалить запись?</h2>
      <p v-if="selected" id="delete-event">«{{ selected.type }}» · {{ formatDate(new Date(selected.createdAt),
        { day: 'numeric', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit' }) }}</p>
      <p>Восстановить её будет нельзя.</p>
      <p v-if="status" role="alert">{{ status }}</p>
      <div class="delete-actions">
        <button autofocus :disabled="!!deletingId" @click="confirmation?.close()">Отмена</button>
        <button class="confirm-delete" :disabled="!!deletingId" @click="remove">
          {{ deletingId ? "Удаляем…" : "Удалить запись" }}
        </button>
      </div>
    </dialog>
  </div>
</template>

<script setup lang="ts">
import ExpandableText from "./ExpandableText.vue";
import { computed, nextTick, ref, watch } from "vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyEvent, EnergyEventKind } from "../api/types";
import { useEnergyStore } from "../stores/energy";
import { journalEntries, localDateKey } from "../lib/day";
import { formatDate } from "../lib/format";

const emit = defineEmits<{ repeat: [event: EnergyEvent]; edit: [event: EnergyEvent] }>();
const energy = useEnergyStore();
const props = defineProps<{ today?: Date }>();
const limit = ref(12);
const expandedId = ref<string | null>(null);
const deletingId = ref<string | null>(null);
const confirmation = ref<HTMLDialogElement>();
const selected = ref<EnergyEvent | null>(null);
const status = ref("");

const kindLabels: Record<EnergyEventKind, string> = {
  drainer: "Забирает силы",
  restorer: "Даёт силы",
};

const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
const factorIds = defineModel<string[]>("factorIds", { required: true });
const factorSet = computed(() => new Set(factorIds.value));
const localDay = defineModel<string>("localDay", { required: true });
const query = ref("");
const kind = ref<EnergyEventKind | "">("");
const term = computed(() => query.value.trim().toLowerCase());
const filtered = computed(() => Boolean(factorIds.value.length || localDay.value || term.value || kind.value));
const entries = computed(() => journalEntries(energy.events, props.today));
const sortedEvents = computed(() => entries.value.filter(event =>
  (!factorSet.value.size || factorSet.value.has(event.id)) &&
  (!localDay.value || (Number.isFinite(Date.parse(event.createdAt)) && localDateKey(new Date(event.createdAt)) === localDay.value)) &&
  (!kind.value || event.kind === kind.value) &&
  (!term.value || event.type.toLowerCase().includes(term.value) || event.context.toLowerCase().includes(term.value))
));

watch([term, kind, localDay], () => { limit.value = 12; });

function reset() {
  factorIds.value = [];
  localDay.value = "";
  query.value = "";
  kind.value = "";
}

const visibleEvents = computed(() => sortedEvents.value.slice(0, props.today ? 3 : limit.value));

function hasEffort(event: EnergyEvent): boolean {
  return event.kind === "restorer" && event.effort != null && Number.isFinite(Number(event.effort));
}

function dateMeta(createdAt: string): string {
  const date = new Date(createdAt);
  if (localDay.value || props.today) return date.toLocaleTimeString("ru-RU", { hour: "2-digit", minute: "2-digit" });
  return Number.isNaN(date.getTime())
    ? "Дата не указана"
    : formatDate(date, { hour: "2-digit", minute: "2-digit" });
}

async function askRemoval(event: EnergyEvent) {
  selected.value = event;
  status.value = "";
  await nextTick();
  confirmation.value?.showModal();
}

async function remove() {
  if (!selected.value || deletingId.value) return;
  const id = selected.value.id;
  status.value = "";
  deletingId.value = id;
  try {
    await energy.removeEvent(id);
    confirmation.value?.close();
    expandedId.value = null;
  } catch (error) {
    status.value = (error as Error)?.message || "Не удалось удалить запись.";
  } finally {
    deletingId.value = null;
  }
}
</script>
<style scoped>
dialog p { overflow-wrap: anywhere; }
.delete-actions { display: flex; flex-wrap: wrap; gap: 12px; margin-top: 18px; }
.delete-actions button { min-height: 44px; padding: 8px 14px; border: 1px solid currentColor; border-radius: 12px; }
.confirm-delete { background: #ffb3a8; color: #411522; }
.journal-end button.repeat { color: var(--accent); display: block; margin-left: auto; }
.filters { display: grid; grid-template-columns: minmax(0, 1fr) 190px; gap: 4px 12px; margin: 12px 0; }
.filters input, .filters select { min-width: 0; }
.results { grid-column: 1 / -1; }
@media (max-width: 540px) { .filters { grid-template-columns: 1fr; } }
</style>
