<template>
  <section ref="panel" class="daily" aria-label="Состояние дня">
    <p v-if="!data && busy" role="status">Загружаем день…</p>
    <template v-if="data">
      <div class="sheet">
        <Spirit :energy="draft.energy ?? 0" />
        <div class="fields">
          <div class="row"><b>Настроение</b><span>{{ moods[draft.mood ?? 0] }}</span></div>
          <div class="scale" role="group" aria-label="Настроение">
            <button v-for="i in 5" :key="i" :aria-label="moods[i]" :title="moods[i]" :disabled="busy"
              :aria-pressed="draft.mood === i" @click="rate('mood', i)">
              <svg viewBox="0 0 32 32" stroke="currentColor" stroke-width="2" fill="none" stroke-linecap="round" aria-hidden="true">
                <circle cx="16" cy="16" r="14"/><path :d="`M11 12v2m10-2v2M10 ${23-i}Q16 ${11+i*3} 22 ${23-i}`"/>
              </svg>
            </button>
          </div>
          <div class="row"><b>Энергия</b><span>{{ draft.energy ? draft.energy + " / 5" : "Нет оценки" }}</span></div>
          <div class="scale energy" role="group" aria-label="Энергия">
            <button v-for="i in 5" :key="i" :aria-label="'Энергия '+i+' из 5'" :aria-pressed="draft.energy === i"
              :disabled="busy" :class="{charged:i <= (draft.energy ?? 0)}" @click="rate('energy', i)"><i></i></button>
          </div>
          <small v-if="current">Обновлено {{ new Date(current.updatedAt).toLocaleTimeString("ru-RU",{hour:"2-digit",minute:"2-digit"}) }}</small>
        </div>
      </div>
      <form v-if="editing" class="survey" @submit.prevent="submit">
        <fieldset :disabled="busy">
          <legend>{{ current ? "Изменить данные дня" : "Как вы сегодня?" }}</legend>
          <small>Можно пропустить любой вопрос. Опрос не меняет нагрузку в плане.</small>
          <QuickScale kind="sleep" label="Сон прошлой ночью" v-model="draft.sleep" v-model:plus="draft.sleepPlus"/>
          <QuickScale kind="steps" label="Шаги сегодня" v-model="draft.steps" v-model:plus="draft.stepsPlus"/>
          <QuickScale kind="screen" label="Экранное время" v-model="draft.screen" v-model:plus="draft.screenPlus"/>
          <div v-for="[key,question] in questions" :key="key" class="choice" role="group" :aria-label="question">
            <p>{{ question }}</p>
            <button v-for="[value,label] in answers" :key="label" type="button" :aria-pressed="draft[key]===value"
              @click="draft[key]=value; if(key==='walk') renewWalk=true">{{ label }}</button>
          </div>
          <details><summary>Личная цель · {{ draft.goal }} шагов</summary>
            <label>Цель в шагах<input type="number" min="1" max="200000" required v-model.number="draft.goal"></label>
          </details>
          <button class="primary-button">{{ busy ? "Сохраняем…" : "Показать бафы и дебафы" }}</button>
          <button v-if="current" type="button" @click="reset">Отмена</button>
        </fieldset>
      </form>
      <template v-else-if="current">
        <Effects :data="data" />
        <button class="link" :disabled="busy" @click="edit">Изменить данные дня</button>
        <div class="row"><h2>Квесты дня</h2><strong>{{ current.experience }} / 60 XP</strong></div>
        <progress :value="current.experience" max="60" aria-label="Опыт за день"></progress>
        <div v-for="[key,title] in quests" :key="key" class="quest">
          <div><b>{{ title }}</b><small>{{ key==='walk' && current.walk && !data.recentWalk ? "Баф истёк · опыт сохранён" : "+10 XP" }}</small></div>
          <button class="link" :disabled="busy" @click="toggle(key)">{{ completed(key) ? "Отменить" : "Готово" }}</button>
        </div>
        <div class="quest"><div><b>{{ measurement("steps",current.steps,current.stepsPlus) }} / {{ current.goal }}</b>
          <small>Дальний путь · +10 XP</small></div><button class="link" :disabled="busy" @click="edit">Ввести шаги</button></div>
      </template>
      <details v-if="data.history.length">
        <summary>История состояния · {{ data.history.length }}</summary>
        <article v-for="h in data.history" :key="h.day">
          <b>{{ h.day.split("-").reverse().join(".") }} · {{ h.experience }} XP</b>
          <p>{{ moods[h.mood ?? 0] }} · Энергия {{ h.energy ?? "—" }}/5</p>
          <small>Сон {{ measurement("sleep",h.sleep,h.sleepPlus) }} · Экран {{ measurement("screen",h.screen,h.screenPlus) }} · {{ measurement("steps",h.steps,h.stepsPlus) }}</small>
        </article>
      </details>
    </template>
    <div v-if="error" role="alert">{{ error }} <button class="link" :disabled="busy" @click="load">Загрузить заново</button></div>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch, onMounted, nextTick } from "vue";
import Spirit from "./Spirit.vue";
import QuickScale from "./QuickScale.vue";
import Effects from "./Effects.vue";
import { empty, measurement, requestDay, type Answers, type Daily, type Quest } from "./day";
import "./daily.css";

const props = defineProps<{ today: Date }>();
const moods = ["Нет оценки","Тяжело","Грустно","Спокойно","Хорошо","Отлично"];
const questions = [["rest","Вы выспались?"],["alcohol","Сегодня употребляли алкоголь?"],["walk","Гуляли за последние 4 часа?"],["stretch","Сегодня уже разминались?"]] as const;
const answers = [[true,"Да"],[false,"Нет"],[null,"Пропустить"]] as const;
const quests = [["walk","Прогулка"],["stretch","Разминка"],["workout","Тренировка"],["music","Музыка"],["talk","Разговор"]] as const;
const data = ref<Daily>();
const current = computed(()=>data.value?.current);
const draft = ref(empty());
const editing = ref(false);
const renewWalk = ref(false);
const busy = ref(false);
const error = ref("");
const panel = ref<HTMLElement>();

async function edit() {
  editing.value = true;
  await nextTick();
  panel.value?.scrollIntoView({block:"start"});
}
async function submit() {
  await save(draft.value);
  await nextTick();
  if (!error.value) panel.value?.scrollIntoView({block:"start"});
  else panel.value?.querySelector('[role="alert"]')?.scrollIntoView({block:"center"});
}

function reset() {
  editing.value = !current.value;
  renewWalk.value = false;
  draft.value = current.value ? { ...current.value, walk: data.value!.recentWalk } : empty();
}
async function sync(input?: Answers) {
  if (busy.value) return;
  busy.value = true;
  error.value = "";
  try {
    const fresh = await requestDay(data.value, input, renewWalk.value);
    if (!fresh) throw new Error("Нет ответа сервера.");
    data.value = fresh;
    reset();
  } catch(e){ error.value = (e as Error).message; }
  finally { busy.value = false; }
}
function load(){ return sync(); }
function save(input: Answers){
  const walk = !renewWalk.value && data.value?.recentWalk == null && current.value ? current.value.walk : input.walk;
  return sync({...input,walk});
}
function rate(key: "mood"|"energy", n:number){
  const value = draft.value[key]===n ? null : n;
  if(editing.value) draft.value[key]=value;
  else if(current.value) void save({...current.value,[key]:value});
}
function completed(key:Quest){ return key==="walk" ? data.value?.recentWalk : current.value?.[key]; }
function toggle(key: Quest){
  if(!current.value)return;
  renewWalk.value=key==="walk";
  void save({...current.value,[key]:!completed(key)});
}
watch(()=>props.today, (now,prior)=>{
  if(now.toDateString()!==prior.toDateString()) void load();
  else if(!editing.value && data.value?.recentWalk!=null && current.value?.walkAt &&
    now.getTime()-Date.parse(current.value.walkAt)>=14400000) void load();
});
onMounted(load);
</script>
