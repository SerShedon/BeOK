<template>
  <section v-for="group in groups" :key="group.label">
    <h2>{{ group.label }} · {{ group.items.length }}</h2>
    <small v-if="!group.items.length">Нет активных эффектов</small>
    <div class="cards">
      <button v-for="item in group.items" :key="item.title" class="tile" :class="group.style"
        @click="selected=item; dialog?.showModal()">
        <svg viewBox="0 0 60 60" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M30 2 54 15V45L30 58 6 45V15Z" opacity=".7" fill="#091c23" stroke-width="1.4"/>
          <path :d="item.icon" stroke-width="3"/>
        </svg>
        <b>{{ item.title }}</b><span>{{ item.detail }}</span>
      </button>
    </div>
  </section>
  <dialog ref="dialog" aria-labelledby="effect-title">
    <div class="row"><h2 id="effect-title">{{ selected?.title }}</h2><button class="close" aria-label="Закрыть" @click="dialog?.close()">×</button></div>
    <p>{{ selected?.detail }}</p>
    <p>{{ selected?.note }}</p>
    <a v-if="selected?.source" :href="selected.source" target="_blank" rel="noopener noreferrer">Открыть исследование ↗</a>
  </dialog>
</template>
<script setup lang="ts">
import { effectLabels, isDebuff } from "./effectLabels";
import { computed, ref } from "vue";
import { measurement, type Daily } from "./day";
const { data } = defineProps<{ data: Daily }>();
const dialog = ref<HTMLDialogElement>();
interface Effect { title:string; detail:string; note:string; icon:string; source?:string }
const selected = ref<Effect>();
const stepsIcon="M15 30L26 41 45 19";
const moon="M39 11A20 20 0 1 0 49 40Q23 42 39 11Z M42 17V29 M36 23H48";
const walk="M16 41 30 13 44 41 30 35Z M30 26V48 M20 48H40";
const stretch="M26 17a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M16 20L30 27 44 20M30 27V35L20 45M30 35L40 45";
const pubmed="https://pubmed.ncbi.nlm.nih.gov/";
const groups=computed(()=>{
  const d=data.current!;
  const sleep=measurement("sleep",d.sleep,d.sleepPlus);
  const entries:Record<string, Effect>={
    ownPath:{title:effectLabels.ownPath,detail:"Вчерашняя цель",icon:stepsIcon,
      note:"Вчера вы завершили личную цель. До конца дня. Выполните свою цель сегодня, чтобы получить баф завтра."},
    momentum:{title:effectLabels.momentum,detail:"Вчерашний квест",icon:walk,
      note:"Вчера вы выполнили квест дня. До конца дня. Любой ежедневный квест сегодня даст этот баф завтра."},
    screen:{title:effectLabels.screen,detail:measurement("screen",d.screen,d.screenPlus),icon:"M19 11H41V49H19Z M26 16H34 M28 43H32",
      note:"Превышен игровой порог 120 минут. Эффект останется до местной полуночи. Исследование проводилось на студентах и не устанавливает универсальный предел.",source:pubmed+"39985031/"},
    tired:{title:effectLabels.tired,detail:sleep,icon:moon,note:"Ваш ответ о сне за прошлую ночь. До конца дня или исправления ответа."},
    rest:{title:effectLabels.rest,detail:sleep,icon:moon,note:"Вы отметили, что выспались. До конца дня."},
    alcohol:{title:effectLabels.alcohol,detail:d.alcohol?(data.yesterday?"Вчера и сегодня":"Сегодня"):"Вчера",icon:"M18 12H42L40 24Q30 39 20 24Z M30 32V47 M20 47H40 M20 21H40",
      note:"Значок виден до конца дня после последнего «Да». Это игровое правило. По нему нельзя судить о трезвости или сроке симптомов.",source:pubmed+"26280593/"},
    indoors:{title:effectLabels.indoors,detail:"За 4 часа",icon:walk,note:"После прогулки отметьте квест. Ответ устаревает через четыре часа. Интервал выбран для игры.",source:"https://pmc.ncbi.nlm.nih.gov/articles/PMC7719906/"},
    walk:{title:effectLabels.walk,detail:"Прогулка",icon:walk,note:"Действует четыре часа с момента отметки. Опыт останется до конца дня."},
    stiff:{title:effectLabels.stiff,detail:"Сегодня",icon:stretch,note:"После разминки можно отметить квест. Эффект истечёт в полночь.",source:pubmed+"30078066/"},
    stretch:{title:effectLabels.stretch,detail:"Разминка",icon:stretch,note:"Разминка отмечена сегодня. Баф действует до полуночи."},
    steps:{title:effectLabels.steps,detail:measurement("steps",d.steps,d.stepsPlus),icon:"M15 30L26 41 45 19",note:"Достигнута личная цель на день — "+d.goal+" шагов.",source:pubmed+"40713949/"},
    workout:{title:effectLabels.workout,detail:"Тренировка",icon:"M11 22V38 M17 17V43 M17 30H43 M43 17V43 M49 22V38 M10 30H17 M43 30H50",note:"Тренировка отмечена до конца дня."},
    music:{title:effectLabels.music,detail:"Музыка",icon:"M22 40V18L44 12V35 M22 25 44 19 M22 40A6 5 0 1 1 10 40A6 5 0 1 1 22 40 M44 35A6 5 0 1 1 32 35A6 5 0 1 1 44 35",note:"Музыка отмечена до конца дня."},
    talk:{title:effectLabels.talk,detail:"Разговор",icon:"M30 49C25 44 10 34 10 24C10 12 24 10 30 21C36 10 50 12 50 24C50 34 35 44 30 49Z",note:"Разговор отмечен до конца дня."},
  };
  return ["bad","good"].map(style=>({style,label:style==="bad"?"Дебафы":"Бафы",
    items:data.effects.filter(k=>entries[k] && isDebuff(k)===(style==="bad")).map(k=>entries[k])}));
});
</script>
<style scoped>
h3 { margin: 14px 0 8px; }
.tile span { font-size: 13px; }
</style>
