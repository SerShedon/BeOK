<template>
  <details class="activity-history" @toggle="open=($event.target as HTMLDetailsElement).open">
    <summary>История активностей</summary>
    <template v-if="open">
      <p>Здесь только созданные дела. День без опроса не считается пропуском.</p>
      <label>Активность
        <select v-model="selected">
          <option value="">Все дела</option>
          <option v-for="root in roots" :key="root.id" :value="root.id">{{ root.title }} · {{ date(root.due) }}</option>
        </select>
      </label>
      <p>Выполнено {{ completed }} · Пропущено {{ missed }}</p>
      <div v-for="q in rows" :key="q.id" class="entry">
        <b>{{ q.title }}</b>
        <small>{{ date(q.occurrence ?? q.due) }} · {{ status(q) }}</small>
        <div v-if="q.completedAt" role="group" aria-label="Как повлияло дело?">
          <small>Как повлияло дело?</small>
          <button v-for="(label,key) in ratings" :key="key" :disabled="busy" :aria-pressed="q.rating===key"
            @click="emit('change',{action:'rate',id:q.id,rating:q.rating===key ? null : key})">{{ label }}</button>
        </div>
      </div>
    </template>
  </details>
</template>
<script setup lang="ts">
import { computed, ref } from "vue";
import type { PersonalQuest, Command } from "./day";
const props=defineProps<{quests:PersonalQuest[];day:string;busy:boolean}>();
const emit=defineEmits<{change:[value:Command]}>();
const selected=ref(""), open=ref(false);
const ratings={helped:"Помогло",neutral:"Без изменений",worse:"Стало хуже"} as const;
const date=(day:string)=>day.split("-").reverse().join(".");
const roots=computed(()=>props.quests.filter(q=>!q.sourceId || q.repeatMask || props.quests.some(x=>x.sourceId===q.id)));
const rows=computed(()=>props.quests.filter(q=>!selected.value || q.id===selected.value || q.sourceId===selected.value)
  .sort((a,b)=>(b.occurrence??b.due).localeCompare(a.occurrence??a.due)));
const overdue=(q:PersonalQuest)=>!q.cancelled && !q.completedAt && q.due<props.day;
const completed=computed(()=>rows.value.filter(q=>q.completedAt).length);
const missed=computed(()=>rows.value.filter(overdue).length);
function status(q:PersonalQuest){
  if(q.cancelled) return "Отменено";
  if(q.completedDay) return "Выполнено "+date(q.completedDay);
  return overdue(q) ? "Пропущено" : "В работе";
}
</script>
<style scoped>
.activity-history { margin:14px 0; overflow-wrap:anywhere; }
.entry { padding:12px 0; border-top:1px solid var(--line); }
select { max-width:100%; }
small { display:block; margin:6px 0; }
button { padding:8px; min-height:44px; border-radius:10px; }
button[aria-pressed=true] { background:#99ebce; color:#102732; }
</style>
