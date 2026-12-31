<template>
  <section class="trends" aria-label="История настроения и энергии">
    <div class="trend-head">
      <h2>Состояние по дням</h2>
      <div role="group" aria-label="Период графиков">
        <button v-for="n in [7,30]" :key="n" :aria-pressed="period===n" @click="period=n">{{ n }} дней</button>
      </div>
    </div>
    <div v-if="hasData" class="plots">
      <figure v-for="metric in metrics" :key="metric.key" :style="{color:metric.color}">
        <figcaption>{{ metric.title }} <small>{{ count(metric.key) }} из {{ period }} дней</small></figcaption>
        <svg v-if="count(metric.key)" viewBox="0 0 324 148" role="img" :aria-label="metric.title+' по дням, от 1 до 5'">
          <g v-for="v in [1,2,3,4,5]" :key="v">
            <text x="2" :y="y(v)+4">{{ v }}</text>
            <line class="grid-line" x1="21" x2="314" :y1="y(v)" :y2="y(v)" />
          </g>
          <path :d="path(metric.key)" stroke="currentColor" fill="none" stroke-width="2.5" stroke-linejoin="round"/>
          <template v-for="(d,i) in days" :key="d.date">
            <circle v-if="d[metric.key]!=null" :cx="x(i)" :cy="y(d[metric.key]!)" :r="period===7?4.5:3" fill="currentColor" stroke="#102632">
              <title>{{ format(d.date) }} · {{ d[metric.key] }}/5</title>
            </circle>
          </template>
          <text x="16" y="143">{{ format(days[0]!.date) }}</text>
          <text x="316" y="143" text-anchor="end">{{ format(data.day) }}</text>
        </svg>
        <p v-else>Нет оценок за этот период.</p>
      </figure>
    </div>
    <p v-else>Пока нет оценок за этот период. Отметьте настроение и энергию на экране «Сегодня».</p>
    <details v-if="hasData">
      <summary>Значения по датам</summary>
      <table>
        <thead><tr><th>Дата</th><th>Настроение</th><th>Энергия</th></tr></thead>
        <tbody><tr v-for="d in days" :key="d.date">
          <th scope="row">{{ format(d.date) }}</th><td>{{ d.mood ?? "—" }}</td><td>{{ d.energy ?? "—" }}</td>
        </tr></tbody>
      </table>
    </details>
    <small v-if="hasData">Шкала от 1 до 5. Разрывы и прочерки означают, что оценки нет.</small>
  </section>
</template>
<script setup lang="ts">
import { computed, ref } from "vue";
import type { Daily } from "./day";
const props=defineProps<{data:Daily}>();
const period=ref(7);
const metrics=[
  {key:"mood", title:"Настроение", color:"#ffd581"},
  {key:"energy", title:"Энергия", color:"#7de9cf"}
] as const;
type Metric=typeof metrics[number]["key"];
const days=computed(()=>{
  const entries=new Map(props.data.history.map(d=>[d.day,d]));
  if(props.data.current) entries.set(props.data.day,props.data.current);
  const end=Date.parse(props.data.day+"T00:00:00Z");
  return Array.from({length:period.value},(_,i)=>{
    const date=new Date(end-(period.value-1-i)*86400000).toISOString().slice(0,10);
    const row=entries.get(date);
    return {date, mood:row?.mood, energy:row?.energy};
  });
});
const format=(date:string)=>date.slice(5).split("-").reverse().join(".");
const count=(key:Metric)=>days.value.filter(d=>d[key]!=null).length;
const hasData=computed(()=>metrics.some(m=>count(m.key)>0));
const x=(i:number)=>22+290*i/(period.value-1);
const y=(v:number)=>12+26*(5-v);
function path(key:Metric){
  return days.value.map((d,i)=>d[key]==null ? "" :
    (days.value[i-1]?.[key]==null?"M":"L")+x(i)+" "+y(d[key])).join(" ");
}
</script>
<style scoped>
.trends { background:var(--surface); padding:18px; border:1px solid var(--line); border-radius:18px; margin-bottom:20px; }
.trend-head,figcaption { display:flex; align-items:center; justify-content:space-between; gap:10px; flex-wrap:wrap; }
button { min-height:44px; padding:8px 12px; border-radius:12px; }
button[aria-pressed=true] { background:var(--soft); color:var(--accent); }
.plots { display:grid; grid-template-columns:repeat(auto-fit,minmax(min(100%,270px),1fr)); gap:18px; margin:18px 0; }
figure { margin:0; min-width:0; }
figcaption { font-weight:700; margin-bottom:12px; }
figcaption small { font-weight:400; }
svg { display:block; width:100%; }
text { fill:var(--muted);font-size:13px; }
.grid-line { stroke:#39525f; }
summary { padding:10px 0; color:var(--accent); }
p { color:var(--muted); margin-top:12px; }
table { width:100%; font-size:14px; text-align:center; margin:10px 0; }
td,th { padding:6px 0; border-bottom:1px solid var(--line); }
</style>
