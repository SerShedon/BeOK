import { defineStore } from "pinia";
import { ref } from "vue";
import { setPlanDay, editPlan, createCheckIn, createRecoveryPlan, loadCheckIns, loadRecoveryPlan } from "../api/client";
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

  let revision = 0;

  async function refreshRecovery(includeCheckIns = true): Promise<void> {
    const current = ++revision;
    try {
      const [loadedPlan, loadedCheckIns] = await Promise.all([loadRecoveryPlan(), includeCheckIns ? loadCheckIns() : []]);
      if (current !== revision) return;
      plan.value = loadedPlan;
      checkIns.value = loadedCheckIns;
      error.value = null;
    } catch (err) {
      if (current !== revision) return;
      error.value = (err as Error)?.message || "Не удалось загрузить план восстановления.";
    }
  }

  async function savePlan(payload: SaveRecoveryPlanPayload, id?: string): Promise<RecoveryPlan | null> {
    const saved = id ? await editPlan(id, payload) : await createRecoveryPlan(payload);
    revision++;
    plan.value = saved;
    if (!id) checkIns.value = [];
    error.value = null;
    return saved;
  }

  async function submitCheckIn(payload: CreateCheckInPayload): Promise<void> {
    const submission = await createCheckIn(payload);
    if (!submission || plan.value?.id !== payload.planId || submission.plan.id !== payload.planId) {
      throw new Error("План изменился. Обновите страницу.");
    }
    revision++;
    plan.value = submission.plan;
    checkIns.value = [submission.checkIn, ...checkIns.value];
  }

  async function setDay(current: RecoveryPlan, done: string[], hidden: string[]) {
    const updated = await setPlanDay(current.id, current.today, done, hidden);
    if (!updated || plan.value?.id !== current.id) return;
    revision++;
    plan.value = updated;
  }

  return { setDay, plan, checkIns, error, refreshRecovery, savePlan, submitCheckIn };
});
