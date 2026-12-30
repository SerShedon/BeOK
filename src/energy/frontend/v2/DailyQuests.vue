<template>
  <button class="link customize" :aria-expanded="editing" @click="editing = !editing">
    {{ editing ? "Закрыть настройки" : "Настроить квесты" }}
    <span v-if="hidden.length"> · {{ visible.length }} из {{ quests.length }}</span>
  </button>
  <fieldset v-if="editing" class="quest-options">
    <legend>Что показывать каждый день?</legend>
    <small>Выбор сохраняется в этом браузере. Скрытие не меняет XP, бафы и дебафы.</small>
    <div>
      <label v-for="[key, title] in quests" :key="key">
        <input type="checkbox" :checked="!hidden.includes(key)" @change="toggleVisibility(key)">
        {{ title }}
      </label>
    </div>
  </fieldset>
  <p v-if="temporary" role="status">Браузер не сохранил выбор. Настройки действуют, пока открыт этот экран.</p>
  <button v-if="hidden.length && (editing || !visible.length)" class="link" @click="save([])">Показать все квесты</button>
  <div v-for="[key, title] in visible" :key="key" class="quest">
    <template v-if="key === 'steps'">
      <div><b>{{ measurement("steps", current.steps, current.stepsPlus) }} / {{ current.goal }}</b>
        <small>Дальний путь · +10 XP</small></div>
      <button class="link" :disabled="store.busy" @click="emit('edit')">Ввести шаги</button>
    </template>
    <template v-else>
      <div><b>{{ title }}</b><small>{{ key === "walk" && current.walk && !recentWalk ? "Баф истёк · опыт сохранён" : "+10 XP" }}</small></div>
      <button class="link" :disabled="store.busy" @click="store.toggle(key)">{{ store.completed(key) ? "Отменить" : "Готово" }}</button>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { profileStorageKey } from "../auth/keycloak";
import { useDailyStore } from "../stores/daily";
import { measurement, type Entry, type Quest } from "./day";

defineProps<{ current: Entry; recentWalk: boolean | null }>();
const emit = defineEmits<{ edit: [] }>();
const store = useDailyStore();
type Key = Quest | "steps";
const quests: [Key, string][] = [
  ["walk", "Прогулка"], ["stretch", "Разминка"], ["workout", "Тренировка"],
  ["music", "Музыка"], ["talk", "Разговор"], ["steps", "Шаги"],
];
const editing = ref(false);
const temporary = ref(false);
const storageKey = profileStorageKey("hidden-quests:v1");
const hidden = ref<Key[]>([]);
const visible = computed(() => quests.filter(([key]) => !hidden.value.includes(key)));

try {
  const saved = storageKey && JSON.parse(localStorage.getItem(storageKey) ?? "[]");
  if (Array.isArray(saved)) hidden.value = quests.map(([key]) => key).filter(key => saved.includes(key));
} catch {
  // Keep the default list if storage is unavailable or malformed.
}

function toggleVisibility(key: Key) {
  save(hidden.value.includes(key) ? hidden.value.filter(item => item !== key) : [...hidden.value, key]);
}

function save(keys: Key[]) {
  hidden.value = keys;
  temporary.value = true;
  if (!storageKey) return;
  try {
    if (keys.length) localStorage.setItem(storageKey, JSON.stringify(keys));
    else localStorage.removeItem(storageKey);
    temporary.value = false;
  } catch {
    // The in-memory selection remains usable.
  }
}
</script>

<style scoped>
.customize { display: block; margin: 8px 0; }
.quest-options { min-width: 0; border: 1px solid var(--line); border-radius: 14px; padding: 12px; }
.quest-options div { display: grid; grid-template-columns: repeat(auto-fit, minmax(124px, 1fr)); }
.quest-options label { display: flex; align-items: center; gap: 6px; min-height: 44px; cursor: pointer; }
.quest-options input { width: 18px; height: 18px; accent-color: var(--accent); }
</style>
