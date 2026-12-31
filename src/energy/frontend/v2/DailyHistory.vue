<template>
  <details v-if="history.length" class="state-history">
    <summary>История состояния <span>{{ history.length }}</span></summary>
    <article v-for="h in history.slice(0,limit)" :key="h.day">
      <div class="date">
        <time :datetime="h.day">{{ format(h.day) }}</time>
        <strong v-if="h.experience">{{ h.experience }} XP</strong>
      </div>
      <div class="ratings">
        <span>{{ moods[h.mood ?? 0] }}</span>
        <span v-if="h.energy!=null">Энергия <b>{{ h.energy }}/5</b></span>
      </div>
      <small v-if="h.sleep!=null || h.screen!=null || h.steps!=null">
        <span v-if="h.sleep!=null">Сон {{ measurement("sleep",h.sleep,h.sleepPlus) }}</span>
        <span v-if="h.screen!=null">Экран {{ measurement("screen",h.screen,h.screenPlus) }}</span>
        <span v-if="h.steps!=null">{{ measurement("steps",h.steps,h.stepsPlus) }}</span>
      </small>
    </article>
    <button v-if="limit<history.length" @click="limit+=7">Показать ещё</button>
  </details>
</template>
<script setup lang="ts">
import { ref } from "vue";
import { measurement, moods, type Daily } from "./day";
defineProps<{ history: Daily["history"] }>();
const limit=ref(7);
const dates=new Intl.DateTimeFormat("ru-RU",{day:"numeric",month:"long",year:"numeric",timeZone:"UTC"});
const format=(day:string)=>dates.format(new Date(day));
</script>
<style scoped>
.state-history{margin:16px 0 24px;padding:0 18px;border:1px solid var(--line);border-radius:18px;background:var(--surface)}
summary{padding:16px 0;font-weight:700;color:var(--accent)}
summary span{margin-left:6px;color:var(--muted)}
article{padding:16px 0;border-top:1px solid var(--line)}
.date,.ratings,small{display:flex;gap:6px 16px;flex-wrap:wrap}
.date,.ratings{justify-content:space-between}
.date{font-weight:700}
strong{color:var(--gold)}
.ratings,small{margin-top:8px;color:var(--muted)}
b{color:var(--accent)}
button{padding:10px 16px;min-height:44px;margin-bottom:16px;border:1px solid var(--line);border-radius:12px;color:var(--accent)}
</style>
