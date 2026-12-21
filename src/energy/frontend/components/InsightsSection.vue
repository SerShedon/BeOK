<template>
  <section class="insights-section" aria-labelledby="insights-title">
    <div class="section-heading">
      <div>
        <p class="section-index">02 / обзор</p>
        <h2 id="insights-title">Повторяющиеся паттерны</h2>
        <p class="section-copy">
          Группировка показывает, что встречается чаще и сильнее влияет на ваш ресурс в текущем периоде.
        </p>
      </div>
    </div>

    <div class="insights-grid">
      <article class="insight-panel drainer-insight">
        <div class="insight-heading">
          <div>
            <span class="insight-mark drain-mark" aria-hidden="true"></span>
            <h3>Потери энергии</h3>
          </div>
          <span class="insight-caption">частота и сила</span>
        </div>
        <MetricList :items="insights?.drainers ?? []" kind="drainer" />
      </article>

      <article class="insight-panel restorer-insight">
        <div class="insight-heading">
          <div>
            <span class="insight-mark restore-mark" aria-hidden="true"></span>
            <h3>Восстановители</h3>
          </div>
          <span class="insight-caption">частота и отдача</span>
        </div>
        <MetricList :items="insights?.restorers ?? []" kind="restorer" />
      </article>
    </div>

    <div class="quick-win-band">
      <div class="quick-win-title">
        <span class="quick-win-icon" aria-hidden="true">+</span>
        <div>
          <p class="panel-index">Приоритет</p>
          <h3>Quick wins</h3>
        </div>
      </div>
      <QuickWins :quick-wins="insights?.quickWins ?? []" />
    </div>
  </section>
</template>

<script setup lang="ts">
import MetricList from "./MetricList.vue";
import QuickWins from "./QuickWins.vue";
import type { EnergyInsights } from "../api/types";

defineProps<{ insights: EnergyInsights | null }>();
</script>
