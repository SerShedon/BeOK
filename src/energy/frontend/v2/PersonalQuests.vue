<template>
  <section class="personal" aria-label="Личные цели">
    <div class="row"><h2>Мои цели</h2><button class="link" @click="open()">＋ Добавить цель</button></div>
    <form v-if="form" @submit.prevent="save">
      <label>Что сделать?<input v-model.trim="form.title" maxlength="120" required pattern=".*\S.*"></label>
      <label>Срок<select v-model.number="form.period" @change="form.due=deadline(form.period)">
        <template v-for="(label,i) in periods" :key="i">
          <option v-if="progress.level >= progress.periodLevels[i]! || originalPeriod===i" :value="i">{{ label }} · {{ progress.rewards[i] }} XP</option>
        </template>
      </select></label>
      <label>Сделать до<input type="date" v-model="form.due" required></label>
      <label>Подарок себе<input v-model.trim="form.gift" :disabled="!!form.receivedAt" maxlength="120" required pattern=".*\S.*"></label>
      <button class="primary-button" :disabled="busy">Сохранить цель · +{{ progress.rewards[form.period] }} XP</button>
      <button type="button" class="link" @click="form=null">Закрыть</button>
    </form>
    <p v-if="due.length" role="status">Ждут подарки · {{ due.length }}</p>
    <div v-for="q in due" :key="q.id" class="card">
      <b>✦ {{ q.gift }}</b><small>За цель «{{ q.title }}»</small>
      <button @click="change({action:'receive',id:q.id})">Подарил себе</button>
      <button @click="later=q.id; reminder=tomorrow()">Напомнить позже</button>
      <form v-if="later===q.id" @submit.prevent="change({action:'remind',id:q.id,reminder})">
        <label>Напомнить с<input type="date" required :min="tomorrow()" v-model="reminder"></label>
        <button>Отложить</button>
      </form>
      <button class="link" @click="change({action:'remind',id:q.id,reminder:null})">Больше не напоминать</button>
    </div>
    <div class="row">
      <button v-for="(label,i) in tabs" :key="label" :aria-pressed="tab===i" @click="tab=i">{{ label }}</button>
    </div>
    <p v-if="!visible.length"><small>{{ ['Добавьте дело и выберите подарок за него.','Нет ожидающих подарков.','Здесь будут завершённые и отменённые цели.'][tab] }}</small></p>
    <article v-for="q in visible" :key="q.id" class="card">
      <b>{{ q.pinned ? "★ " : "" }}{{ q.title }}</b>
      <small>{{ periods[q.period] }} · до {{ date(q.due) }} · {{ q.reward }} XP</small>
      <p>✦ {{ q.gift }}</p>
      <small v-if="q.receivedAt">Получено {{ date(q.receivedAt) }}</small>
      <small v-if="q.cancelled">Отменено</small>
      <template v-else-if="q.completedAt">
        <small>Выполнено {{ date(q.completedAt) }}</small>
        <button v-if="!q.receivedAt" @click="change({action:'receive',id:q.id})">Подарил себе</button>
        <button class="link" @click="change({action:'undo',id:q.id})">Вернуть в работу</button>
      </template>
      <template v-else>
        <button class="primary-button" @click="change({action:'complete',id:q.id})">✓ Выполнить · +{{ q.reward }} XP</button>
        <button class="link" @click="open(q)">Изменить цель</button>
        <button v-if="progress.level>=4" class="link" @click="change({action:'pin',id:q.id})">{{ q.pinned?'Открепить':'Закрепить' }}</button>
        <button class="link" @click="change({action:'cancel',id:q.id})">Отменить цель</button>
      </template>
      <details v-if="(progress.level>=5 || q.repeatMask) && !q.cancelled && (!q.completedAt || q.repeatMask)">
        <summary>Повторять по дням · {{ q.repeatMask?'включено':'выкл.' }}</summary>
        <small>В выбранные дни после опроса появится новая дневная цель с тем же подарком.</small>
        <button v-if="progress.level<5" @click="change({action:'repeat',id:q.id,repeatMask:0})">Отключить повтор</button>
        <template v-else>
        <button v-for="(name,i) in weekdays" :key="i" :aria-pressed="!!(q.repeatMask & bit(i))"
          @click="change({action:'repeat',id:q.id,repeatMask:q.repeatMask ^ bit(i)})">{{ name }}</button>
        </template>
      </details>
    </article>
  </section>
</template>
<script setup lang="ts">
import { computed, ref } from "vue";
import type { Command, PersonalQuest, Progress } from "./day";
import { useDailyStore } from "../stores/daily";
const props=defineProps<{ progress:Progress; day:string; busy:boolean }>();
const store=useDailyStore();
const periods=["День","Неделя","Месяц","Год"];
const tabs=["Активные","Подарки","История целей"];
const weekdays=["Пн","Вт","Ср","Чт","Пт","Сб","Вс"];
const bit=(i:number)=>1<<((i+1)%7);
const tab=ref(0), later=ref(""), reminder=ref("");
const form=ref<Pick<PersonalQuest,"title"|"period"|"due"|"gift"> & Partial<PersonalQuest> | null>(null);
const originalPeriod=computed(()=>props.progress.quests.find(q=>q.id===form.value?.id)?.period);
const due=computed(()=>tab.value===0 ? props.progress.quests.filter(q=>q.completedAt&&!q.receivedAt&&q.reminder&&q.reminder<=props.day):[]);
const visible=computed(()=>props.progress.quests.filter(q=>tab.value===0 ? !q.cancelled&&!q.completedAt :
  tab.value===1 ? q.completedAt&&!q.receivedAt : q.cancelled||q.completedAt||q.receivedAt));
const date=(s:string)=>s.length===10?s.split("-").reverse().join("."):new Date(s).toLocaleDateString("ru-RU");
function deadline(period:number,offset=0){
  const d=new Date(props.day+"T00:00:00Z");
  if(period===1)d.setUTCDate(d.getUTCDate()+(7-d.getUTCDay())%7);
  if(period===2)d.setUTCMonth(d.getUTCMonth()+1,0);
  if(period===3)d.setUTCMonth(11,31);
  d.setUTCDate(d.getUTCDate()+offset);
  return d.toISOString().slice(0,10);
}
const tomorrow=()=>deadline(0,1);
function open(q?:PersonalQuest){
  form.value=q?{...q}:{title:"",gift:"",period:0,due:props.day};
}
async function change(cmd:Command){
  if(props.busy)return;
  await store.change(cmd);
  if(store.error)return;
  later.value="";
  if(["create","edit","undo"].includes(cmd.action)){form.value=null;tab.value=0}
}
function save(){
  const {title,gift,period,due,id}=form.value!;
  return change({action:id?"edit":"create",title,gift,period,due,id});
}
</script>
<style scoped>
.personal{margin:18px 0;padding:16px;background:#102632;border:1px solid #41616c;border-radius:20px}
.card{padding:14px 0;border-top:1px solid #41616c;margin-top:12px;overflow-wrap:anywhere}
.card p,.card>b{color:#ffde92}
small,label{display:block;margin:6px 0}
button{padding:9px 10px;border-radius:12px;min-height:44px}
button[aria-pressed=true]{background:#99ebce;color:#102732}
input,select{display:block;width:100%;min-width:0;padding:10px;border-radius:10px;background:#081b25;color:var(--ink);border:1px solid #587581}
</style>
