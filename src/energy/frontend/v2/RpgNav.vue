<template>
  <header class="rail">
    <div class="crest">
      <svg viewBox="0 0 48 48" width="38" aria-hidden="true">
        <circle cx="24" cy="24" r="19" fill="none" stroke="currentColor"/>
        <path d="M24 0 29 19 48 24 29 29 24 48 19 29 0 24 19 19Z" fill="currentColor"/>
        <path d="m24 14 5 10-5 10-5-10z" fill="#163346"/>
      </svg>
      BeOK
    </div>
    <AccountMenu />
    <nav aria-label="Разделы">
      <button v-for="(page,i) in pages" :key="page" :aria-current="active === page ? 'page' : undefined"
        @click="$emit('select',page)">
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.65"
          stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path :d="icons[i]"/>
        </svg>
        {{ labels[i] }}
      </button>
    </nav>
    <a :href="classic" aria-label="Классика v1">← Классика v1</a>
  </header>
</template>

<script setup lang="ts">
import AccountMenu from "../components/AccountMenu.vue";
import "./expedition.css";
type Page = "Сегодня" | "Журнал" | "Неделя" | "План" | "Самооценка";
defineProps<{ pages: readonly Page[]; active: Page; classic: string }>();
defineEmits<{ select: [page: Page] }>();
const labels = ["Сегодня","Дневник","Неделя","План","Опросы"];
const icons = [
  "M2 20h20M2 15h20M6 15a6 6 0 0 1 12 0M12 3v2M3 6l2 2M21 6l-2 2",
  "M5 3h14v18H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2M7 3v18m4-13h5m-5 4h4",
  "M3 20h18M5 16v-5m5 5V4m5 12V8m5 8V6",
  "M5 21V4m0 1q3-4 8-1t7-1v10q-3 3-7 1t-8 0",
  "M9 4H5v17h14V4h-4M9 2h6v4H9zM8 11l2 2 5-4m-7 8h7",
];
</script>
