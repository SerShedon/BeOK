<template>
  <section ref="panel" class="daily" aria-label="Состояние дня">
    <p v-if="!data && busy" role="status">Загружаем день…</p>
    <template v-if="data">
      <div class="sheet">
        <Spirit :energy="draft.energy ?? 0" :face="faces[(draft.mood ?? 0)-1]" />
        <div class="fields">
          <div class="row"><b>Настроение</b><small v-if="current?.moodAt && draft.mood === current.mood">{{ time(current.moodAt) }}</small><span>{{ moods[draft.mood ?? 0] }}</span></div>
          <div class="scale" role="group" aria-label="Настроение">
            <button v-for="i in 5" :key="i" :aria-label="moods[i]" :title="moods[i]" :style="{'--tone':faces[i-1]![0]}" :disabled="busy"
              :aria-pressed="draft.mood === i" @click="rate('mood', i)">
              <svg viewBox="0 0 36 36" stroke="currentColor" stroke-width="2" fill="none" stroke-linecap="round" aria-hidden="true">
                <circle cx="18" cy="18" r="16"/><path :d="faces[i-1]![1]"/>
              </svg>
            </button>
          </div>
          <div class="row"><b>Энергия</b><small v-if="current?.energyAt && draft.energy === current.energy">{{ time(current.energyAt) }}</small><span>{{ draft.energy ? draft.energy + " / 5" : "Нет оценки" }}</span></div>
          <div class="scale energy" role="group" aria-label="Энергия">
            <button v-for="i in 5" :key="i" :aria-label="'Энергия '+i+' из 5'" :aria-pressed="draft.energy === i"
              :disabled="busy" :style="{'--tone':charges[i-1],'--glow':i*3+'px'}" @click="rate('energy', i)">
              <svg viewBox="0 0 40 24" aria-hidden="true" stroke="currentColor" stroke-width="2" fill="none">
                <rect x="2" y="3" width="33" height="18" rx="4"/><path d="M38 9v6"/>
                <rect x="5" y="6" :width="(i-1)*6.75" height="12" rx="1.5" stroke="none" fill="currentColor"/>
              </svg>
            </button>
          </div>
        </div>
      </div>
      <section v-if="progress" class="level">
        <strong>Уровень {{ level }} · {{ names[level] }}</strong>
        <div class="row"><span>Сегодня +{{ progress.today }} XP</span><b>Всего {{ progress.total }} XP</b></div>
        <div class="xp-track" role="progressbar" aria-label="Общий опыт" aria-valuemin="0"
          :aria-valuemax="target" :aria-valuenow="Math.min(progress.total,target)"
          :aria-valuetext="level===names.length-1 ? 'Все уровни открыты' : progress.total+' из '+target+' XP'">
          <div :style="{width:(level===names.length-1?100:Math.min(100,progress.total*100/target))+'%'}"></div>
        </div>
        <small v-if="level===1">Оцените настроение и энергию, чтобы открыть опрос и квесты.</small>
        <small v-else-if="level<names.length-1">До уровня {{ level+1 }} ещё {{ target - progress.total }} XP · {{ unlocks[level+1] }}</small>
        <small v-if="level>=8">За последние 7 дней · {{ progress.week }} XP</small>
        <p v-if="pinned">★ {{ pinned.title }}</p>
        <Teleport to="body">
          <div v-if="opened" :key="opened" class="unlock" role="status">
            <div class="medal" aria-hidden="true">{{ opened }}</div>
            <b>Уровень {{ opened }} · {{ names[opened] }}</b>
            <span>Открыто · {{ reward }}</span>
          </div>
        </Teleport>
      </section>
      <form v-if="editing && level>1" class="survey" @submit.prevent="submit">
        <fieldset :disabled="busy">
          <legend>{{ current ? "Изменить данные дня" : "Как вы сегодня?" }}</legend>
          <small>Можно пропустить любой вопрос. Опрос не меняет нагрузку в плане.</small>
          <QuickScale kind="sleep" label="Сон прошлой ночью" v-model="draft.sleep" v-model:plus="draft.sleepPlus"/>
          <QuickScale kind="steps" label="Шаги сегодня" v-model="draft.steps" v-model:plus="draft.stepsPlus"/>
          <QuickScale kind="screen" label="Экранное время" v-model="draft.screen" v-model:plus="draft.screenPlus"/>
          <div v-for="[key,question] in questions" :key="key" class="choice" role="group" :aria-label="question">
            <p>{{ question }}</p>
            <button v-for="[value,label] in answers" :key="label" type="button" :aria-pressed="draft[key]===value"
              @click="draft[key]=value; if(key==='walk') walkEdited=true">{{ label }}</button>
          </div>
          <details><summary>Личная цель · {{ draft.goal }} шагов</summary>
            <label>Цель в шагах<input type="number" min="1" max="200000" required v-model.number="draft.goal"></label>
          </details>
          <button class="primary-button">{{ busy ? "Сохраняем…" : "Показать бафы и дебафы" }}</button>
          <button v-if="current" type="button" @click="reset">Отмена</button>
        </fieldset>
      </form>
      <template v-else-if="current && level>1">
        <Effects :data="data" />
        <button class="link" :disabled="busy" @click="edit">Изменить данные дня</button>
        <PersonalQuests v-if="progress && level>=3" :key="data.day" :progress="progress" :day="data.day" :busy="busy"/>
        <div class="row"><h2>Квесты дня</h2><strong>{{ current.experience }} / 60 XP</strong></div>
        <progress :value="current.experience" max="60" aria-label="Опыт за день"></progress>
        <div v-for="[key,title] in quests" :key="key" class="quest">
          <div><b>{{ title }}</b><small>{{ key==='walk' && current.walk && !data.recentWalk ? "Баф истёк · опыт сохранён" : "+10 XP" }}</small></div>
          <button class="link" :disabled="busy" @click="toggle(key)">{{ completed(key) ? "Отменить" : "Готово" }}</button>
        </div>
        <div class="quest"><div><b>{{ measurement("steps",current.steps,current.stepsPlus) }} / {{ current.goal }}</b>
          <small>Дальний путь · +10 XP</small></div><button class="link" :disabled="busy" @click="edit">Ввести шаги</button></div>
      </template>
      <DailyHistory v-if="level>1" :history="data.history" :moods="moods" />
    </template>
    <div v-if="error" role="alert">{{ error }} <button class="link" :disabled="busy" @click="load">Загрузить заново</button></div>
  </section>
</template>

<script setup lang="ts">
import PersonalQuests from "./PersonalQuests.vue";
import { computed, ref, watch, onMounted, nextTick } from "vue";
import DailyHistory from "./DailyHistory.vue";
import Spirit from "./Spirit.vue";
import QuickScale from "./QuickScale.vue";
import Effects from "./Effects.vue";
import { measurement } from "./day";
import { useDailyStore } from "../stores/daily";
import { storeToRefs } from "pinia";
import "./daily.css";

const time = (value: string) => new Date(value).toLocaleTimeString("ru-RU", {hour:"2-digit", minute:"2-digit"});
const props = defineProps<{ today: Date }>();
const moods = ["Нет оценки","Тяжело","Грустно","Спокойно","Хорошо","Отлично"];
const questions = [["rest","Вы выспались?"],["alcohol","Сегодня употребляли алкоголь?"],["walk","Гуляли за последние 4 часа?"],["stretch","Сегодня уже разминались?"]] as const;
const answers = [[true,"Да"],[false,"Нет"],[null,"Пропустить"]] as const;
const quests = [["walk","Прогулка"],["stretch","Разминка"],["workout","Тренировка"],["music","Музыка"],["talk","Разговор"]] as const;
const store = useDailyStore();
const { data, current, draft, editing, walkEdited, busy, error } = storeToRefs(store);
const { load, reset, save, rate, toggle, completed } = store;
const panel = ref<HTMLElement>();
const faces = [
  ["#a6baff","M9 13Q12 13 15 10 M21 10Q24 13 27 13 M12 16v1 M24 16v1 M11 26Q18 18 25 26"],
  ["#8ad7fa","M12 14v3 M24 14v3 M12 25Q18 20 24 25"],
  ["#8aebd6","M12 14v3 M24 14v3 M13 23h10"],
  ["#d3f895","M12 13v3 M24 13v3 M11 21Q18 30 25 21"],
  ["#ffda71","M9 16q3-6 6 0 M21 16q3-6 6 0 M9 20Q18 33 27 20"],
];
const charges=["#ff9989","#ffbb75","#ffda79","#a8eb99","#6df4d6"];
const names=["","Пробуждение","Первые шаги","Инициатива","Фокус","Ритм","Наблюдатель","Планировщик","Аналитик",
  "Самопознание","Исследователь","Равновесие","Стратег","Осознанность","Глубина","Архитектор будущего"];
const unlocks=["","","Опрос и квесты дня","Цели на день и подарки","Закрепление цели","Повторы","Дневник",
  "Цели на неделю","Аналитика недели","Недельный опрос","Карта факторов","План восстановления","Цели на месяц",
  "Оценка нагрузки и упрощение плана","Выгорание · BAT-12","Цели на год"];
const progress=computed(()=>data.value?.progress);
const pinned=computed(()=>progress.value?.quests.find(q=>q.pinned));
const reward=ref("");
const opened=ref(0);
const level=computed(()=>Math.max(progress.value?.level??1, draft.value.energy && draft.value.mood ? 2 : 1));
const target=computed(()=>progress.value?.thresholds[Math.min(Math.max(level.value,2),names.length-2)] ?? 20);
let ready=false;
watch(level,(n,prev,onCleanup)=>{
  if(!progress.value || n<=prev || !ready)return;
  reward.value=unlocks.slice(prev+1,n+1).join(" · ");
  opened.value=n;
  const timer=setTimeout(()=>opened.value=0,3000);
  onCleanup(()=>{clearTimeout(timer);opened.value=0});
});

async function edit() {
  editing.value = true;
  await nextTick();
  panel.value?.scrollIntoView({block:"start"});
}
async function submit() {
  await save(draft.value, walkEdited.value);
  await nextTick();
  if (!error.value) panel.value?.scrollIntoView({block:"start"});
  else panel.value?.querySelector('[role="alert"]')?.scrollIntoView({block:"center"});
}

watch(()=>props.today, (now,prior)=>{
  if(now.toDateString()!==prior.toDateString()) void load();
  else if(!editing.value && data.value?.recentWalk!=null && current.value?.walkAt &&
    now.getTime()-Date.parse(current.value.walkAt)>=14400000) void load();
});
onMounted(async()=>{await load(); ready=true});
</script>
