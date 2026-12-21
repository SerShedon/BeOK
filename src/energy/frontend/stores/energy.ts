import { defineStore } from "pinia";
import { ref } from "vue";
import {
  createEnergyEvent,
  deleteEnergyEvent,
  loadEnergyEvents,
  loadInsights,
} from "../api/client";
import type { CreateEnergyEventPayload, EnergyEvent, EnergyInsights } from "../api/types";

export const useEnergyStore = defineStore("energy", () => {
  const events = ref<EnergyEvent[]>([]);
  const insights = ref<EnergyInsights | null>(null);
  const error = ref<string | null>(null);

  async function refreshEnergy(): Promise<void> {
    try {
      const [loadedEvents, loadedInsights] = await Promise.all([loadEnergyEvents(), loadInsights()]);
      events.value = loadedEvents;
      insights.value = loadedInsights;
      error.value = null;
    } catch (err) {
      events.value = [];
      insights.value = null;
      error.value = (err as Error)?.message || "Не удалось загрузить журнал.";
      throw err;
    }
  }

  async function addEvent(payload: CreateEnergyEventPayload): Promise<void> {
    await createEnergyEvent(payload);
    await refreshEnergy();
  }

  async function removeEvent(id: string): Promise<void> {
    await deleteEnergyEvent(id);
    await refreshEnergy();
  }

  return { events, insights, error, refreshEnergy, addEvent, removeEvent };
});
