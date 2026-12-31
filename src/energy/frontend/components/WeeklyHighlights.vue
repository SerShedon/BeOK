<template>
  <section class="highlights" aria-label="Сравнение событий">
    <h2>События за 7 дней</h2>
    <p>По вашим оценкам. Сила — среднее за одно событие, частота — число записей. Нажмите на событие, чтобы открыть записи.</p>
    <div class="groups">
      <div v-for="(label,key) in labels" :key="key" class="group">
        <h3>{{ label }}</h3>
        <div class="events">
        <small v-if="!leaders[key].length">Нет подходящих оценок</small>
        <button v-for="row in leaders[key]" :key="row.type" @click="emit('factor',row.eventIds)">
          <span>{{ row.type }} →</span>
          <small v-if="key==='mostFrequentLoss'">{{ row.count }} {{ pluralizeRecords(row.count) }}</small>
          <small v-else>{{ score(key,row.average) }} · {{ row.count }} {{ pluralizeRecords(row.count) }}</small>
        </button>
        </div>
      </div>
    </div>
    <small>Настроение оценивается отдельно от энергии, от −2 до +2. Пропуски не учитываются.</small>
  </section>
</template>
<script setup lang="ts">
import { pluralizeRecords } from "../lib/format";
import type { WeeklyLeaders } from "../api/types";
defineProps<{leaders:WeeklyLeaders}>();
const emit=defineEmits<{factor:[ids:string[]]}>();
const labels={
  strongestLoss:"Сильнее всего забирает силы", mostFrequentLoss:"Чаще всего забирает силы",
  strongestGain:"Лучше всего возвращает силы", moodLoss:"Сильнее всего портит настроение",
  moodGain:"Больше всего поднимает настроение"
};
const number=new Intl.NumberFormat("ru-RU",{maximumFractionDigits:2});
const score=(key:string,value:number)=>key.startsWith("mood")
  ? (value>0?"+":"")+number.format(value) : number.format(value)+" из 5";
</script>
<style scoped>
.highlights { margin:26px 0; }
p { margin:10px 0; color:var(--muted); }
.groups { margin:16px 0; background:var(--surface); padding:0 18px; border:1px solid var(--line); border-radius:16px; container-type:inline-size; }
.group { display:grid; grid-template-columns: minmax(0,1fr); gap:8px; align-items:center; padding:16px 0; }
.group+.group { border-top:1px solid var(--line); }
h3 { font-size:16px; }
.events { display:grid; grid-template-columns:repeat(auto-fit,minmax(min(100%,150px),1fr)); gap:6px 16px; }
button { min-width:0; text-align:left; padding:6px 0; color:var(--accent); overflow-wrap:anywhere; }
button small { font-weight:400; }
@container (min-width:520px) { .group { grid-template-columns:32% minmax(0,1fr); gap:20px; } }
small { margin-top:4px; }
</style>
