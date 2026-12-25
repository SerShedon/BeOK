<template>
  <div class="actions-list">
    <EmptyState
      v-if="actions.length === 0"
      message="Сначала добавьте несколько событий. Здесь появится короткий список действий на ближайшую неделю."
    />
    <article v-for="(action, index) in actions" :key="action.actionKey" class="action-item">
      <span class="action-number">{{ String(index + 2).padStart(2, "0") }}</span>
      <div>
        <div class="action-title"><ExpandableText :text="action.title" :key="action.title" :limit="120" /></div>
        <p class="action-detail">{{ action.detail }}</p>
        <ActionFeedback :action="action" />
      </div>
      <div class="action-tags">
        <span class="action-tag effect">{{ action.effect }}</span>
        <span class="action-tag">{{ action.difficulty }}</span>
      </div>
    </article>
  </div>
</template>

<script setup lang="ts">
import ActionFeedback from "./ActionFeedback.vue";
import ExpandableText from "./ExpandableText.vue";
import EmptyState from "./EmptyState.vue";
import type { EnergyAction } from "../api/types";

defineProps<{ actions: EnergyAction[] }>();
</script>
