<template>
  <article class="panel journal-panel">
    <div class="panel-heading journal-heading">
      <div>
        <p class="panel-index">Лента</p>
        <h2>Последние записи</h2>
      </div>
      <span class="count-label">{{ events.length }} {{ pluralizeRecords(events.length) }}</span>
    </div>
    <div class="journal-list" aria-live="polite">
      <EmptyState
        v-if="sortedEvents.length === 0"
        message="Здесь появятся события, которые вы будете замечать в течение недели."
      />
      <article v-for="event in visibleEvents" :key="event.id" class="journal-item">
        <div class="journal-main">
          <div class="journal-title-line">
            <span class="journal-title" :title="event.type">{{ event.type }}</span>
            <span class="kind-badge" :class="event.kind">{{ kindLabels[event.kind] }}</span>
          </div>
          <p class="journal-context">{{ event.context }}</p>
          <div class="journal-meta">
            <span>{{ dateMeta(event.createdAt) }}</span>
            <span>Влияние {{ event.impact }}/5</span>
            <span v-if="hasEffort(event)">Стоимость {{ event.effort }}/5</span>
          </div>
        </div>
        <button
          class="delete-entry"
          type="button"
          :disabled="deletingId === event.id"
          :aria-label="`Удалить запись «${event.type}»`"
          @click="remove(event)"
        >
          Удалить
        </button>
      </article>
      <p v-if="sortedEvents.length > 12" class="form-note">
        Показаны последние 12 записей из {{ events.length }}.
      </p>
      <p class="form-status" role="status" aria-live="polite">{{ status }}</p>
    </div>
  </article>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyEvent, EnergyEventKind } from "../api/types";
import { useEnergyStore } from "../stores/energy";
import { formatDate, pluralizeRecords } from "../lib/format";

const energy = useEnergyStore();
const events = computed(() => energy.events);
const deletingId = ref<string | null>(null);
const status = ref("");

const kindLabels: Record<EnergyEventKind, string> = {
  drainer: "Потеря энергии",
  restorer: "Восстановитель",
};

const sortedEvents = computed(() =>
  [...events.value].sort(
    (first, second) => new Date(second.createdAt).getTime() - new Date(first.createdAt).getTime(),
  ),
);

const visibleEvents = computed(() => sortedEvents.value.slice(0, 12));

function hasEffort(event: EnergyEvent): boolean {
  return event.kind === "restorer" && event.effort != null && Number.isFinite(Number(event.effort));
}

function dateMeta(createdAt: string): string {
  const date = new Date(createdAt);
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
