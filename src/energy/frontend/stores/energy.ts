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

  let revision = 0;

  async function refreshEnergy(): Promise<void> {
    const current = ++revision;
    const [journal, summary] = await Promise.allSettled([loadEnergyEvents(), loadInsights()]);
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

  async function removeEvent(id: string): Promise<void> {
    await deleteEnergyEvent(id);
    events.value = events.value.filter(item => item.id !== id);
    await refreshEnergy();
  }

  return { events, insights, error, refreshEnergy, addEvent, removeEvent };
});
