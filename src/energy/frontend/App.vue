<template>
  <header class="site-header">
    <div class="shell header-inner">
      <div>
        <p class="eyebrow">BeOK / личный ритм</p>
        <h1>Энергобаланс</h1>
        <p class="header-copy">
          Замечайте, что забирает ресурс, и собирайте небольшие способы его вернуть.
        </p>
      </div>
      <div class="header-meta">
        <div class="period-block" aria-label="Период обзора">
          <span class="period-label">Обзор за 7 дней</span>
          <strong>{{ periodLabel }}</strong>
        </div>
        <div v-if="authEnabled" class="auth-block">
          <span class="period-label">{{ currentUsername ? "Вы вошли как" : "Вход" }}</span>
          <strong v-if="currentUsername">{{ currentUsername }}</strong>
          <button v-if="currentUsername" type="button" class="auth-logout" @click="logout">
            Выйти
          </button>
          <span v-else class="auth-note">{{ authError ?? "Перенаправление на страницу входа…" }}</span>
        </div>
      </div>
    </div>
  </header>

  <main class="shell main-content">
    <section class="intro-row" aria-labelledby="intro-title">
      <div>
        <p class="section-index">01 / журнал</p>
        <h2 id="intro-title">Что меняет ваш ресурс</h2>
        <p class="section-copy">
          Фиксируйте конкретные ситуации сразу или в конце дня. Через неделю здесь появятся
          повторяющиеся паттерны, а не абстрактная оценка состояния.
        </p>
      </div>
      <PeriodSummary :insights="energyStore.insights" />
    </section>

    <p v-if="energyStore.error" role="alert" class="form-note">
      {{ energyStore.error }}
      <button type="button" @click="energyStore.refreshEnergy()">Повторить загрузку</button>
    </p>

    <section class="workspace-grid" aria-label="Журнал событий">
      <article class="panel log-panel">
        <div class="panel-heading">
          <div>
            <p class="panel-index">Запись</p>
            <h2>Добавить событие</h2>
          </div>
          <span class="status-dot" aria-hidden="true"></span>
        </div>
        <EventForm />
      </article>
      <JournalList />
    </section>

    <InsightsSection :insights="energyStore.insights" />

    <section class="actions-section" aria-labelledby="actions-title">
      <div class="section-heading">
        <div>
          <p class="section-index">03 / фокус недели</p>
          <h2 id="actions-title">Следующие небольшие шаги</h2>
          <p class="section-copy">
            Короткий список на неделю: ожидаемый эффект и сложность видны до того, как вы решите попробовать.
          </p>
        </div>
      </div>
      <ActionsList :actions="energyStore.insights?.actions ?? []" />
    </section>

    <section class="actions-section" aria-labelledby="recovery-title">
      <div class="section-heading">
        <div>
          <p class="section-index">04 / восстановление</p>
          <h2 id="recovery-title">Цель и ограниченный фокус-план</h2>
          <p class="section-copy">
            Сформулируйте один реалистичный фокус на короткий горизонт. Если цель слишком широкая, система попросит сузить ее.
          </p>
        </div>
      </div>
      <p v-if="recoveryStore.error" role="alert" class="form-note">
        {{ recoveryStore.error }}
        <button type="button" @click="recoveryStore.refreshRecovery()">Повторить загрузку</button>
      </p>
      <section class="workspace-grid" aria-label="Recovery focus">
        <RecoveryPlanForm />
        <RecoveryPlanCard :plan="recoveryStore.plan" :check-ins-count="recoveryStore.checkIns.length" />
      </section>
    </section>

    <CheckInForm />
  </main>

  <footer class="site-footer">
    <div class="shell footer-inner">
      <span>BeOK</span>
      <p>Эта страница помогает наблюдать за повседневным ресурсом и не является медицинской диагностикой.</p>
    </div>
  </footer>
</template>

<script setup lang="ts">
import { computed, onMounted } from "vue";
import PeriodSummary from "./components/PeriodSummary.vue";
import EventForm from "./components/EventForm.vue";
import JournalList from "./components/JournalList.vue";
import InsightsSection from "./components/InsightsSection.vue";
import ActionsList from "./components/ActionsList.vue";
import RecoveryPlanForm from "./components/RecoveryPlanForm.vue";
import RecoveryPlanCard from "./components/RecoveryPlanCard.vue";
import CheckInForm from "./components/CheckInForm.vue";
import { useEnergyStore } from "./stores/energy";
import { useRecoveryStore } from "./stores/recovery";
import { formatPeriod } from "./lib/format";
import { authEnabled, authError, currentUsername, logout } from "./auth/keycloak";

const energyStore = useEnergyStore();
const recoveryStore = useRecoveryStore();

const periodLabel = computed(() => {
  const period = energyStore.insights?.period;
  if (!period) return "—";
  return formatPeriod(new Date(period.startAt), new Date(period.endAt));
});

onMounted(async () => {
  await Promise.allSettled([energyStore.refreshEnergy(), recoveryStore.refreshRecovery()]);
});
</script>
