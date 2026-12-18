import { defineStore } from "pinia";
import { ref } from "vue";
import { createCheckIn, createRecoveryPlan, loadCheckIns, loadRecoveryPlan } from "../api/client";
import type {
  CreateCheckInPayload,
  RecoveryCheckIn,
  RecoveryPlan,
  SaveRecoveryPlanPayload,
} from "../api/types";

export const useRecoveryStore = defineStore("recovery", () => {
  const plan = ref<RecoveryPlan | null>(null);
  const checkIns = ref<RecoveryCheckIn[]>([]);
  const error = ref<string | null>(null);

  async function refreshRecovery(): Promise<void> {
    try {
      const [loadedPlan, loadedCheckIns] = await Promise.all([loadRecoveryPlan(), loadCheckIns()]);
      plan.value = loadedPlan;
      checkIns.value = loadedCheckIns;
      error.value = null;
    } catch (err) {
      plan.value = null;
      checkIns.value = [];
      error.value = (err as Error)?.message || "Не удалось загрузить план восстановления.";
      throw err;
    }
  }

  async function savePlan(payload: SaveRecoveryPlanPayload): Promise<RecoveryPlan | null> {
    const saved = await createRecoveryPlan(payload);
    plan.value = saved;
    return saved;
  }

  async function submitCheckIn(payload: CreateCheckInPayload): Promise<void> {
    const submission = await createCheckIn(payload);
    if (!submission) return;
    plan.value = submission.plan;
    checkIns.value = [submission.checkIn, ...checkIns.value];
  }

  return { plan, checkIns, error, refreshRecovery, savePlan, submitCheckIn };
});
