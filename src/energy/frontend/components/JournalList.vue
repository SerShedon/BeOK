<template>
  <div class="journal-list">
    <EmptyState v-if="!visibleEvents.length"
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
import { computed, ref } from "vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyEvent, EnergyEventKind } from "../api/types";
import { useEnergyStore } from "../stores/energy";
import { journalEntries } from "../lib/day";
import { formatDate } from "../lib/format";

const energy = useEnergyStore();
const props = defineProps<{ today?: Date }>();
const limit = ref(12);
const deletingId = ref<string | null>(null);
const status = ref("");

const kindLabels: Record<EnergyEventKind, string> = {
  drainer: "Забирает силы",
  restorer: "Даёт силы",
};

const sortedEvents = computed(() => journalEntries(energy.events, props.today));

const visibleEvents = computed(() => sortedEvents.value.slice(0, props.today ? 3 : limit.value));

function hasEffort(event: EnergyEvent): boolean {
  return event.kind === "restorer" && event.effort != null && Number.isFinite(Number(event.effort));
}

function dateMeta(createdAt: string): string {
  const date = new Date(createdAt);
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
