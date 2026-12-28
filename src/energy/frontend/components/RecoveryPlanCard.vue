<template>
  <section v-if="plan" class="plan">
    <small>До {{ plan.endDate.split("-").reverse().join(".") }} включительно · {{ checkInsCount }} {{ pluralizeRecords(checkInsCount) }}</small>
    <h2>{{ plan.goal.text }}</h2>
    <p>{{ plan.goal.criteria }}</p>
    <div class="adjustment">
      <strong>Нагрузка · {{ plan.loadScore }}</strong>
      <template v-if="plan.dailyAdjustment">
        <small>По отметке за {{ formatDate(new Date(plan.dailyAdjustment.checkInAt)) }}</small>
        <p>{{ plan.dailyAdjustment.note }}</p>
      </template>
    </div>
    <h3>Приоритеты</h3>
    <ul><li v-for="item in plan.priorities" :key="item">{{ item }}</li></ul>
    <h3>Восстановление</h3>
    <ul><li v-for="item in plan.practices" :key="item">{{ item }}</li></ul>
    <PlanLog :plan="plan" />
  </section>
  <EmptyState v-else message="Выберите одну цель и несколько простых шагов. После этого можно будет отмечать состояние." />
</template>

<script setup lang="ts">
import PlanLog from "./PlanLog.vue";
import EmptyState from "./EmptyState.vue";
import type { RecoveryPlan } from "../api/types";
import { formatDate, pluralizeRecords } from "../lib/format";

defineProps<{ plan: RecoveryPlan | null; checkInsCount: number }>();
</script>
