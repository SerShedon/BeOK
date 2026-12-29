<template>
  <section class="quick">
    <div class="row"><strong>{{ label }}</strong><output>{{ value == null ? "Не указано" : measurement(kind, value, !!plus) }}</output></div>
    <div class="values" role="group" :aria-label="label">
      <button v-for="(n,i) in options" :key="n" type="button" :class="{filled:value != null && value >= n}"
        :aria-pressed="value === n && !!plus === (i === 5)" @click="set(n,i === 5)">
        {{ labels[i] }}
      </button>
    </div>
    <div class="row">
      <button type="button" @click="exact = !exact" :aria-expanded="exact">{{ exact ? "Скрыть ввод" : "Ввести точнее" }}</button>
      <button v-if="value != null" type="button" @click="set(null)">Сбросить ответ</button>
    </div>
    <label v-show="exact">{{ kind === "steps" ? "Количество шагов" : "Всего минут" }}
      <input type="number" :aria-label="label + (kind === 'steps' ? ', шаги' : ', минуты')" :value="value" min="0"
        :max="kind === 'steps' ? 200000 : 1440" @input="input">
    </label>
    <small v-if="kind === 'screen'">Свыше 120 минут — дебаф до полуночи. После подтверждения снять его нельзя.</small>
  </section>
</template>
<script setup lang="ts">
import { computed, ref } from "vue";
import { measurement, type Metric } from "./day";
const { kind, label } = defineProps<{ kind: Metric; label: string }>();
const value = defineModel<number | null>({ required: true });
const plus = defineModel<boolean>("plus", { required: true });
const exact = ref(false);
const options = computed(() => ({
  sleep: [300,360,420,480,540,600],
  steps: [1000,3000,5000,7000,10000,15000],
  screen: [30,60,120,180,240,360],
})[kind]);
const labels = computed(() => options.value.map((n,i) => {
  const suffix = i === 5 ? "+" : "";
  return kind === "steps" ? n/1000 + suffix + " тыс." : n < 60 ? n + " м" : n/60 + suffix + " ч";
}));
function set(n:number|null, open = false) {
  value.value = n;
  plus.value = open;
}
function input(e:Event) {
  const field = e.target as HTMLInputElement;
  set(field.value ? Number(field.value) : null);
}
</script>
