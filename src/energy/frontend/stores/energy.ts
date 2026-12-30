import { defineStore } from "pinia";
import { ref } from "vue";
import {
  createEnergyEvent,
  updateEnergyEvent,
  deleteEnergyEvent,
  loadEnergyEvents,
  loadInsights,
  rateAction,
} from "../api/client";
import type { ActionRating, CreateEnergyEventPayload, EnergyEvent, EnergyInsights } from "../api/types";

export const useEnergyStore = defineStore("energy", () => {
  const events = ref<EnergyEvent[]>([]);
  const insights = ref<EnergyInsights | null>(null);
  const error = ref<string | null>(null);

  let revision = 0;

  let insightsEnabled = true;
  async function refreshEnergy(includeInsights = insightsEnabled): Promise<void> {
    insightsEnabled = includeInsights;
    const current = ++revision;
    const [journal, summary] = await Promise.allSettled([loadEnergyEvents(), includeInsights ? loadInsights() : null]);
    if (current !== revision) return;
    if (journal.status === "fulfilled") events.value = journal.value;
    if (summary.status === "fulfilled") insights.value = summary.value;
    const missing = [];
    if (journal.status === "rejected") missing.push("журнал");
    if (summary.status === "rejected") missing.push("аналитику");
    error.value = missing.length
      ? "Не удалось обновить " + missing.join(" и ") + ". Данные могут быть устаревшими."
      : null;
  }

  async function addEvent(payload: CreateEnergyEventPayload): Promise<void> {
    const saved = await createEnergyEvent(payload);
    if (saved) events.value = [saved, ...events.value.filter(item => item.id !== saved.id)];
    await refreshEnergy();
  }

  async function editEvent(id: string, payload: CreateEnergyEventPayload) {
    const updated = await updateEnergyEvent(id, payload);
    if (updated) events.value = events.value.map(item => item.id === id ? updated : item);
    await refreshEnergy();
  }

  async function removeEvent(id: string): Promise<void> {
    await deleteEnergyEvent(id);
    events.value = events.value.filter(item => item.id !== id);
    await refreshEnergy();
  }

  const pendingRatings = ref(new Set<string>());

  async function setRating(key: string, rating: ActionRating | null) {
    if (pendingRatings.value.has(key)) return;
    pendingRatings.value.add(key);
    try {
      await rateAction(key, rating);
      const action = insights.value?.actions.find(item => item.actionKey === key);
      if (action) action.rating = rating;
    } finally {
      pendingRatings.value.delete(key);
    }
  }

  return { events, insights, error, refreshEnergy, addEvent, editEvent, removeEvent, pendingRatings, setRating };
});
