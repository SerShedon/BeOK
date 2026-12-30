<template>
  <section v-if="plan" class="plan">
    <small>До {{ plan.endDate.split("-").reverse().join(".") }} включительно · {{ checkInsCount }} {{ pluralizeRecords(checkInsCount) }}</small>
    <h2>{{ plan.goal.text }}</h2>
    <p>{{ plan.goal.criteria }}</p>
    <div v-if="canLoad" class="adjustment">
      <strong>Нагрузка · {{ plan.loadScore }}</strong>
      <template v-if="plan.dailyAdjustment">
        <small>По отметке за {{ formatDate(new Date(plan.dailyAdjustment.checkInAt)) }}</small>
        <p v-if="plan.loadScore === plan.dailyAdjustment.baselineLoad">{{ plan.dailyAdjustment.note }}</p>
      </template>
    </div>
    <PlanSteps :can-load="canLoad" :key="plan.id + plan.today" :plan="plan" />
    <PlanLog :plan="plan" />
  </section>
  <EmptyState v-else message="Выберите одну цель и несколько простых шагов. Затем отмечайте выполненные шаги." />
</template>

<script setup lang="ts">
import PlanSteps from "./PlanSteps.vue";
import PlanLog from "./PlanLog.vue";
import EmptyState from "./EmptyState.vue";
import type { RecoveryPlan } from "../api/types";
import { formatDate, pluralizeRecords } from "../lib/format";

defineProps<{ plan: RecoveryPlan | null; checkInsCount: number; canLoad:boolean }>();
</script>
