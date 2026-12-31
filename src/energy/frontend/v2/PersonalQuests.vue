<template>
  <section class="personal" aria-label="Личные цели">
    <div class="row"><h2>Мои цели</h2><button v-if="!form" class="link" @click="open()">＋ Добавить цель</button></div>
    <button v-if="progress.level>=5 && !form" class="link" @click="openActivity">＋ Своя активность</button>
    <form ref="goalForm" v-if="form" @submit.prevent="save">
      <h3 v-if="activity">Активность на сегодня</h3>
      <label>Что сделать?<input v-model.trim="form.title" maxlength="120" required pattern=".*\S.*"></label>
      <template v-if="activity">
        <small>Первое дело появится сегодня. Выберите хотя бы один день повтора. В эти дни дело появится после опроса.</small>
        <RepeatDays :mask="mask" :disabled="busy" @select="mask=$event" />
        <button type="button" class="link" :disabled="busy" @click="mask=127">Каждый день</button>
      </template>
      <label v-else>Срок<select v-model.number="form.period" @change="form.due=deadline(form.period)">
        <template v-for="(label,i) in periods" :key="i">
          <option v-if="progress.level >= progress.periodLevels[i]! || originalPeriod===i" :value="i">{{ label }} · {{ progress.rewards[i] }} XP</option>
        </template>
      </select></label>
      <label v-if="!activity">Сделать до<input type="date" v-model="form.due" required></label>
      <label v-if="!form.id && !activity && predecessors.length">После какой цели?
        <select v-model="form.previousId">
          <option :value="null">Независимая цель</option>
          <option v-for="q in predecessors" :key="q.id" :value="q.id">{{ q.title }} · {{ date(q.due) }}</option>
        </select>
      </label>
      <label v-if="steps.length || form.stepKey">Шаг плана восстановления
        <select v-model="form.stepKey" @change="form.planId=form.stepKey ? recovery.plan?.id : null">
          <option :value="null">Без связи</option>
          <option v-for="step in steps" :key="step.key" :value="step.key">{{ step.label }}</option>
        </select>
        <small v-if="form.stepKey">Выполнение отметит видимый шаг действующего плана. Возврат цели оставит отметку в плане.</small>
      </label>
      <label>Подарок себе<input v-model.trim="form.gift" :disabled="!!form.receivedAt" maxlength="120" required pattern=".*\S.*"></label>
      <template v-if="activity">
        <small>За каждое выполнение · +{{ progress.rewards[0] }} XP и подарок</small>
        <small id="schedule-hint" role="status" class="schedule-hint">{{ !mask ? "Выберите день недели выше или нажмите «Каждый день»." : "" }}</small>
        <button class="primary-button" :aria-describedby="!mask ? 'schedule-hint' : undefined" :disabled="busy || !mask">Создать активность</button>
      </template>
      <button v-else class="primary-button" :disabled="busy">Сохранить цель · +{{ progress.rewards[form.period] }} XP</button>
      <button type="button" class="link" @click="form=null">Закрыть</button>
    </form>
    <p v-if="due.length" role="status">Ждут подарки · {{ due.length }}</p>
    <div v-for="q in due" :key="q.id" class="card">
      <b>✦ {{ q.gift }}</b><small>За цель «{{ q.title }}»</small>
      <div class="gift-actions">
        <button class="gift-claim" @click="change({action:'receive',id:q.id})">Подарил себе</button>
        <button class="gift-secondary" @click="later=q.id; reminder=tomorrow()">Напомнить позже</button>
      </div>
      <form v-if="later===q.id" @submit.prevent="change({action:'remind',id:q.id,reminder})">
        <label>Напомнить с<input type="date" required :min="tomorrow()" v-model="reminder"></label>
        <button>Отложить</button>
      </form>
      <button class="link" @click="change({action:'remind',id:q.id,reminder:null})">Больше не напоминать</button>
    </div>
    <div class="row tabs">
      <button v-for="(label,i) in tabs" :key="label" :aria-pressed="tab===i" @click="tab=i">{{ label }}<span v-if="i<2"> ({{ i===0 ? active.length : gifts.length }})</span></button>
      <button v-if="progress.level>=5" :aria-pressed="tab===3" @click="tab=3">Расписание</button>
    </div>
    <section v-if="tab===3" class="rest">
      <h3>Общие дни отдыха · {{ restLabel }}</h3>
      <small>С завтрашнего дня в отмеченные дни не появятся новые повторы. Уже созданные дела останутся.</small>
      <RepeatDays :mask="progress.restDays" :disabled="busy" @select="change({action:'rest',repeatMask:$event})" />
    </section>
    <ActivityHistory v-if="tab===2" :quests="progress.quests" :day="day" :busy="busy" @change="change" />
    <p v-if="tab!==2 && !visible.length"><small>{{ ['Добавьте дело и выберите подарок за него.','Нет ожидающих подарков.','Здесь будут завершённые и отменённые цели.','Повторов пока нет. Добавьте свою активность или включите повтор у цели.'][tab] }}</small></p>
    <article v-for="q in visible" :key="q.id" class="card">
      <b>{{ q.pinned ? "★ " : "" }}{{ q.title }}</b>
      <template v-if="tab===3">
        <small>После опроса в выбранные дни · ✦ {{ q.gift }}</small>
        <RepeatDays :mask="q.repeatMask" :disabled="busy" @select="repeat(q.id,$event)" />
        <button class="link" :disabled="busy" @click="repeat(q.id,0)">Отключить повтор</button>
      </template>
      <template v-else>
      <small>{{ periods[q.period] }} · до {{ date(q.due) }} · {{ q.reward }} XP</small>
      <small v-if="q.previousId">После цели «{{ byId.get(q.previousId)?.title }}»</small>
      <small v-if="q.stepKey && !q.completedAt">Шаг плана · {{ q.stepKey.slice(2) }}{{ linked(q) ? '' : ' · сейчас недоступен' }}</small>
      <p>✦ {{ q.gift }}</p>
      <small v-if="q.receivedAt">Получено {{ date(q.receivedAt) }}</small>
      <small v-if="q.cancelled">Отменено</small>
      <template v-else-if="q.completedAt">
        <small>Выполнено {{ date(q.completedAt) }}</small>
        <div class="gift-actions">
          <button class="gift-claim" v-if="!q.receivedAt" @click="change({action:'receive',id:q.id})">Подарил себе</button>
          <button class="gift-secondary" @click="change({action:'undo',id:q.id})">Вернуть в работу</button>
        </div>
      </template>
      <template v-else>
        <small v-if="q.previousId && !byId.get(q.previousId)?.completedAt">Сначала выполните предыдущую цель</small>
        <button v-else class="primary-button" @click="change({action:'complete',id:q.id})">✓ Выполнить · +{{ q.reward }} XP</button>
        <button class="link" @click="open(q)">Изменить цель</button>
        <button v-if="progress.level>=4" class="link" @click="change({action:'pin',id:q.id})">{{ q.pinned?'Открепить':'Закрепить' }}</button>
        <button class="link" :disabled="busy" @click="askCancel(q)">Отменить цель</button>
      </template>
      <details v-if="!q.previousId && (progress.level>=5 || q.repeatMask) && !q.cancelled && (!q.completedAt || q.repeatMask)">
        <summary>Повторять по дням · {{ q.repeatMask?'включено':'выкл.' }}</summary>
        <small>В выбранные дни после опроса появится новая дневная цель с тем же подарком.</small>
        <button v-if="progress.level<5" @click="change({action:'repeat',id:q.id,repeatMask:0})">Отключить повтор</button>
        <RepeatDays v-else :mask="q.repeatMask" :disabled="busy" @select="repeat(q.id,$event)" />
      </details>
      </template>
    </article>
    <dialog ref="confirm" aria-labelledby="cancel-title" aria-describedby="cancel-name"
      @cancel="busy && $event.preventDefault()">
      <h2 id="cancel-title">Отменить цель?</h2>
      <p id="cancel-name">«{{ cancelling?.title }}»</p>
      <p>Цель останется в истории. Вернуть её в работу будет нельзя.</p>
      <p v-if="cancelling?.repeatMask">Повторы этой цели прекратятся.</p>
      <p v-if="cancelError" role="alert">{{ cancelError }}</p>
      <div class="row">
        <button autofocus :disabled="busy" @click="confirm?.close()">Оставить цель</button>
        <button class="danger" :disabled="busy" @click="cancelGoal">Подтвердить отмену</button>
      </div>
    </dialog>
  </section>
</template>
<script setup lang="ts">
import { computed, ref, nextTick } from "vue";
import type { Command, PersonalQuest, Progress } from "./day";
import { useDailyStore } from "../stores/daily";
import RepeatDays from "./RepeatDays.vue";
import ActivityHistory from "./ActivityHistory.vue";
import { useRecoveryStore } from "../stores/recovery";
const props=defineProps<{ progress:Progress; day:string; busy:boolean }>();
const store=useDailyStore();
const recovery=useRecoveryStore();
const byId=computed(()=>new Map(props.progress.quests.map(q=>[q.id,q])));
const predecessors=computed(()=>props.progress.quests.filter(q=>!q.cancelled));
const steps=computed(()=>{
  const plan=recovery.plan;
  if(!plan) return [];
  const hidden=plan.log.days.find(d=>d.date===plan.today)?.hidden ?? [];
  return [...plan.priorities.map(s=>({key:"p:"+s,label:"Приоритет · "+s})),
    ...plan.practices.map(s=>({key:"r:"+s,label:"Практика · "+s}))].filter(s=>!hidden.includes(s.key));
});
const linked=(q:PersonalQuest)=>q.planId===recovery.plan?.id && steps.value.some(s=>s.key===q.stepKey);
const restLabel=computed(()=>["Пн","Вт","Ср","Чт","Пт","Сб","Вс"]
  .filter((_,i)=>props.progress.restDays & (1<<((i+1)%7))).join(", ") || "нет");
const periods=["День","Неделя","Месяц","Год"];
const tabs=["Активные","Подарки","История целей"];
const activity=ref(false), mask=ref(0);
const repeat=(id:string, repeatMask:number)=>change({action:"repeat",id,repeatMask});
const tab=ref(0), later=ref(""), reminder=ref("");
const form=ref<Pick<PersonalQuest,"title"|"period"|"due"|"gift"> & Partial<PersonalQuest> | null>(null);
const originalPeriod=computed(()=>props.progress.quests.find(q=>q.id===form.value?.id)?.period);
const due=computed(()=>tab.value===0 ? props.progress.quests.filter(q=>q.completedAt&&!q.receivedAt&&q.reminder&&q.reminder<=props.day):[]);
const active=computed(()=>props.progress.quests.filter(q=>!q.cancelled&&!q.completedAt));
const gifts=computed(()=>props.progress.quests.filter(q=>q.completedAt&&!q.receivedAt));
const visible=computed(()=>tab.value===0 ? active.value : tab.value===1 ? gifts.value :
  tab.value===3 ? props.progress.quests.filter(q=>!q.cancelled&&q.repeatMask>0) : []);
const confirm=ref<HTMLDialogElement>(), cancelling=ref<PersonalQuest>(), cancelError=ref("");
async function askCancel(q:PersonalQuest){
  cancelling.value=q;
  cancelError.value="";
  await nextTick();
  confirm.value?.showModal();
}
async function cancelGoal(){
  if(props.busy || !cancelling.value)return;
  const id=cancelling.value.id;
  await change({action:"cancel",id});
  cancelError.value=store.error;
  if(!cancelError.value){
    if(form.value?.id===id) form.value=null;
    confirm.value?.close();
  }
}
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
  activity.value=false;
  form.value=q?{...q,stepKey:linked(q)?q.stepKey:null,planId:linked(q)?q.planId:null}:
    {title:"",gift:"",period:0,due:props.day,stepKey:null,previousId:null};
}
const goalForm=ref<HTMLFormElement>();
async function startExperiment(step:string){
  if(form.value)return;
  open();
  form.value!.title=step;
  await nextTick();
  goalForm.value?.querySelector("input")?.focus();
}
defineExpose({form,startExperiment});
function openActivity(){
  open();
  activity.value=true;
  mask.value=0;
}
async function change(cmd:Command){
  if(props.busy)return;
  const refresh=cmd.action==="complete" && cmd.id && byId.value.get(cmd.id)?.planId;
  await store.change(cmd);
  if(store.error)return;
  if(refresh && recovery.plan) await recovery.refreshRecovery(props.progress.level>=13 || !!props.progress.saved?.checkIns);
  later.value="";
  if(["create","activity","edit","undo"].includes(cmd.action)){form.value=null;tab.value=0}
}
function save(){
  const {title,gift,period,due,id,planId,stepKey,previousId}=form.value!;
  const fields={title,gift,period,due,planId,stepKey,previousId};
  if(activity.value) return change({action:"activity",...fields,repeatMask:mask.value});
  return change({action:id?"edit":"create",...fields,id});
}
</script>
<style scoped>
.personal{margin:18px 0;padding:16px;background:#102632;border:1px solid #41616c;border-radius:20px}
.rest{margin:20px 0;overflow-wrap:anywhere}
dialog p{margin:14px 0;overflow-wrap:anywhere}
dialog .row{flex-wrap:wrap;gap:12px;margin-top:22px}
.danger{color:#441827;background:#ffb5a9}
.tabs{margin:12px 0 18px}
.tabs button{overflow-wrap:anywhere}
.card{padding:14px 0;border-top:1px solid #41616c;margin-top:12px;overflow-wrap:anywhere}
.card p,.card>b{color:#ffde92}
.tabs { flex-wrap:wrap; justify-content:flex-start; gap:4px; }
.tabs:has(button:nth-child(4)) { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); }
.schedule-hint{color:#ffde92;font-weight:600;margin:12px 0 0}
.schedule-hint:empty{margin:0}
small,label{display:block;margin:6px 0}
button{padding:9px 10px;border-radius:12px;min-height:44px}
button[aria-pressed=true]{background:#99ebce;color:#102732}
input,select{display:block;width:100%;min-width:0;padding:10px;border-radius:10px;background:#081b25;color:var(--ink);border:1px solid #587581}
</style>
