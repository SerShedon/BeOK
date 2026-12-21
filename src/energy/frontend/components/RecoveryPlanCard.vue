<template>
  <article class="panel journal-panel">
    <div class="panel-heading journal-heading">
      <div>
        <p class="panel-index">Результат</p>
        <h2>Активный план</h2>
      </div>
      <span class="count-label">{{ checkInsCount }} {{ pluralizeRecords(checkInsCount) }}</span>
    </div>
    <div class="actions-list" aria-live="polite">
      <EmptyState
        v-if="!plan"
        message="Создайте короткую цель и ограниченный фокус-план. После этого ежедневный check-in сможет адаптировать день."
      />
      <article v-else class="action-item">
        <span class="action-number">GO</span>
        <div>
          <div class="action-title">{{ plan.goal.text }}</div>
          <p class="action-detail">
            Горизонт: {{ plan.goal.horizonDays }} дн. · Критерий: {{ plan.goal.criteria }}
          </p>
          <div class="journal-meta">
            <span>Приоритеты: {{ plan.priorities.join("; ") }}</span>
            <span>Практики: {{ plan.practices.join("; ") }}</span>
          </div>
          <p v-if="plan.dailyAdjustment?.note" class="form-note">{{ plan.dailyAdjustment.note }}</p>
        </div>
        <div class="action-tags">
          <span class="action-tag">Нагрузка: {{ plan.loadScore }}</span>
        </div>
      </article>
    </div>
  </article>
</template>

<script setup lang="ts">
import EmptyState from "./EmptyState.vue";
import type { RecoveryPlan } from "../api/types";
import { pluralizeRecords } from "../lib/format";

defineProps<{ plan: RecoveryPlan | null; checkInsCount: number }>();
</script>
