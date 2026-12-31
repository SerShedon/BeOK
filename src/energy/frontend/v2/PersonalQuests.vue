<template>
  <section class="personal" aria-label="Личные цели">
    <div class="row"><h2>Мои цели</h2>
      <button class="add-goal" aria-haspopup="dialog" @click="open()">＋ Добавить цель</button>
    </div>
    <dialog class="editor" ref="editor" aria-labelledby="goal-title" @cancel.prevent="closeEditor">
    <form v-if="form" @submit.prevent="save">
      <div class="fields">
      <h2 id="goal-title">{{ form.id ? "Изменить цель" : "Новая цель" }}</h2>
      <label>Что сделать?<input autofocus v-model.trim="form.title" maxlength="120" required pattern=".*\S.*"></label>
      <label>Срок<select v-model.number="form.period" @change="form.due=deadline(form.period)">
        <template v-for="(label,i) in periods" :key="i">
          <option v-if="progress.level >= progress.periodLevels[i]! || originalPeriod===i" :value="i">{{ label }} · {{ progress.rewards[i] }} XP</option>
        </template>
      </select></label>
      <label>Сделать до<input type="date" v-model="form.due" required></label>
      <label v-if="!form.id && predecessors.length">После какой цели?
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
      <details v-if="canRepeat" class="schedule">
        <summary>Повторять · {{ mask===127 ? "каждый день" : mask ? "по дням" : "нет" }}</summary>
        <small>Первое дело — сегодня. В выбранные дни после опроса появится новая цель с тем же подарком.</small>
        <RepeatDays :mask="mask" :disabled="busy" @select="mask=$event" />
        <button type="button" class="every-day" :aria-pressed="mask===127" :disabled="busy" @click="mask=mask===127?0:127">Каждый день</button>
        <button v-if="mask" type="button" class="link" @click="mask=0">Без повтора</button>
      </details>
      <p role="alert" v-if="editorError">{{ editorError }}</p>
      </div>
      <div class="editor-buttons">
        <button class="primary-button" :disabled="busy">Сохранить цель · +{{ progress.rewards[form.period] }} XP</button>
        <button type="button" class="link" :disabled="busy" @click="closeEditor">Закрыть</button>
      </div>
    </form>
    </dialog>
    <div class="row tabs">
      <button v-for="(label,i) in tabs" :key="label" :class="{waiting:i===1 && hasReminder}" :aria-description="i===1 && hasReminder ? 'Есть напоминание о подарке' : undefined" :aria-pressed="tab===i" @click="tab=i">{{ label }}<span v-if="i<2"> ({{ i===0 ? active.length : gifts.length }})</span></button>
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
        <template v-if="!q.receivedAt">
          <small v-if="q.reminder">Напоминание · {{ date(q.reminder) }}</small>
          <button class="gift-secondary" @click="later=q.id; reminder=tomorrow()">Напомнить позже</button>
          <form v-if="later===q.id" @submit.prevent="change({action:'remind',id:q.id,reminder})">
            <label>Напомнить с<input type="date" required :min="tomorrow()" v-model="reminder"></label>
            <button>Отложить</button>
          </form>
          <button v-if="q.reminder" class="link" @click="change({action:'remind',id:q.id,reminder:null})">Больше не напоминать</button>
        </template>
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
import { computed, ref, nextTick, watch } from "vue";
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
const mask=ref(0), editor=ref<HTMLDialogElement>(), editorError=ref("");
const repeat=(id:string, repeatMask:number)=>change({action:"repeat",id,repeatMask});
const tab=ref(0), later=ref(""), reminder=ref("");
const form=ref<Pick<PersonalQuest,"title"|"period"|"due"|"gift"> & Partial<PersonalQuest> | null>(null);
const canRepeat=computed(()=>props.progress.level>=5 && form.value?.period===0 && form.value.due===props.day && !form.value.id && !form.value.previousId);
watch(canRepeat,allowed=>{if(!allowed) mask.value=0});
const originalPeriod=computed(()=>props.progress.quests.find(q=>q.id===form.value?.id)?.period);
const active=computed(()=>props.progress.quests.filter(q=>!q.cancelled&&!q.completedAt));
const gifts=computed(()=>props.progress.quests.filter(q=>q.completedAt&&!q.receivedAt));
const hasReminder=computed(()=>gifts.value.some(q=>q.reminder && q.reminder<=props.day));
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
let opener:HTMLElement|null;
function closeEditor(){
  if(props.busy)return;
  editor.value?.close();
  form.value=null;
  opener?.focus({preventScroll:true});
}
async function open(q?:PersonalQuest,title=""){
  opener=document.activeElement as HTMLElement;
  mask.value=0;
  editorError.value="";
  form.value=q?{...q,stepKey:linked(q)?q.stepKey:null,planId:linked(q)?q.planId:null}:
    {title,gift:"",period:0,due:props.day,stepKey:null,previousId:null};
  await nextTick();
  editor.value?.showModal();
}
function startExperiment(step:string){
  if(!form.value) return open(undefined,step);
}
defineExpose({form,startExperiment});
async function change(cmd:Command){
  if(props.busy)return;
  const refresh=cmd.action==="complete" && cmd.id && byId.value.get(cmd.id)?.planId;
  await store.change(cmd);
  if(store.error){editorError.value=store.error;return;}
  if(refresh && recovery.plan) await recovery.refreshRecovery(props.progress.level>=13 || !!props.progress.saved?.checkIns);
  later.value="";
  if(["create","activity","edit","undo"].includes(cmd.action)){
    tab.value=0;
    await nextTick();
    if(form.value) closeEditor();
  }
}
function save(){
  const {title,gift,period,due,id,planId,stepKey,previousId}=form.value!;
  const fields={title,gift,period,due,planId,stepKey,previousId};
  if(canRepeat.value && mask.value) return change({action:"activity",...fields,repeatMask:mask.value});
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
.add-goal{background:#99ebce;color:#102732;padding:11px 16px}
.add-goal:hover{background:#baf9df}
.schedule{margin:16px 0}
.schedule summary{color:var(--accent);cursor:pointer}
.every-day,.gift-secondary{border:1px solid #86b8c4;padding:10px 16px}
.tabs button[aria-pressed=true]{color:#adf4dc;background:#1b3944;box-shadow:inset 0 -3px #83cfbb}
.tabs .waiting{position:relative}
.waiting::after{content:"";position:absolute;top:5px;right:5px;width:8px;height:8px;border-radius:50%;background:#ffde92}
.editor{padding:0;overflow:hidden}
.editor form{display:flex;flex-direction:column;max-height:calc(92dvh - 2px)}
.fields{padding:18px;overflow:auto;overscroll-behavior:contain}
.fields label{margin:14px 0 0}
.editor-buttons{display:flex;align-items:center;gap:12px;padding:12px 16px;border-top:1px solid var(--line)}
.editor-buttons .primary-button{margin:0;flex:1}
.schedule :deep(.repeat-days){display:grid;grid-template-columns:repeat(7,minmax(0,1fr))}
.schedule :deep(.repeat-days button){min-width:0;padding:4px 0}
small,label{display:block;margin:6px 0}
button{padding:9px 10px;border-radius:12px;min-height:44px}
button[aria-pressed=true]{background:#99ebce;color:#102732}
input,select{display:block;width:100%;min-width:0;padding:10px;border-radius:10px;background:#081b25;color:var(--ink);border:1px solid #587581}
</style>
