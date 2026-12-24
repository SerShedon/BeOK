<template>
  <section class="insights-section" aria-labelledby="insights-title">
    <h2 id="insights-title">Что влияет на вашу энергию</h2>
    <div class="insights-grid">
      <article class="insight-panel drainer-insight">
        <div class="insight-heading">
          <div>
            <span class="insight-mark drain-mark" aria-hidden="true"></span>
            <h3>Что забирает силы</h3>
          </div>
          <span class="insight-caption">частота и сила</span>
        </div>
        <MetricList :items="insights?.drainers ?? []" kind="drainer" />
      </article>

      <article class="insight-panel restorer-insight">
        <div class="insight-heading">
          <div>
            <span class="insight-mark restore-mark" aria-hidden="true"></span>
            <h3>Что даёт силы</h3>
          </div>
          <span class="insight-caption">частота и отдача</span>
        </div>
        <MetricList :items="insights?.restorers ?? []" kind="restorer" />
      </article>
    </div>

    <div class="quick-win-band">
      <h3>Легко повторить</h3>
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
