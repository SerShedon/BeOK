<template>
  <section class="direction" aria-label="Поиск направления">
    <button class="link" :aria-expanded="open" :disabled="busy" @click="toggle">
      {{ open ? "Закрыть и очистить черновик" : "Что для меня важно?" }}
    </button>
    <template v-if="open">
      <h2>Моё направление</h2>
      <p>Можно пока не знать ответа, рассмотреть несколько идей или пропустить любой вопрос.</p>
      <p>Текст останется на этом экране до закрытия. Чтобы вернуться к нему позже, сохраните запись в аккаунте.</p>
      <p v-if="demo">Демо временное. Записи видны всем, кто выберет этот профиль. Используйте вымышленные примеры.</p>
      <form ref="form" autocomplete="off" @submit.prevent>
        <fieldset :disabled="busy">
          <label>Когда мне было интересно или я чувствовал смысл?
            <textarea v-model="draft.moment" rows="2" maxlength="2000" placeholder="Например, когда помог другу разобраться в сложной теме"></textarea>
          </label>
          <label>Захотелось бы мне продолжать, если бы никто об этом не узнал?
            <textarea v-model="draft.wish" rows="2" maxlength="2000"></textarea>
          </label>
          <label>Какой маленький шаг я хочу попробовать?
            <input v-model="draft.step" maxlength="120" placeholder="Провести одно занятие для друга">
          </label>
          <button v-if="canTransfer && draft.step.trim()" type="button" class="link" @click="emit('step',draft.step.trim())">Только шаг в черновик цели</button>
          <h3>После эксперимента</h3>
          <p>Важное дело может утомлять. Что означают эти оценки, решаете вы.</p>
          <label v-for="(label,key) in scores" :key="key">{{ label }}
            <select v-model="draft[key]">
              <option :value="null">Пропустить</option>
              <option v-for="i in 5" :key="i" :value="i">{{ i }} из 5</option>
            </select>
          </label>
          <label>Что я заметил и что хочу изменить?
            <textarea v-model="draft.notes" rows="2" maxlength="2000"></textarea>
          </label>
          <button type="button" class="primary-button" :disabled="!filled" @click="save">Сохранить в аккаунте</button>
        </fieldset>
      </form>
      <p role="status">{{ message }}</p>
      <button class="link" :disabled="busy" @click="load">Мои размышления</button>
      <p v-if="entries?.length===0">Сохранённых записей пока нет.</p>
      <div v-for="item in entries" :key="item.id" class="reflection">
        <b>{{ new Date(item.createdAt).toLocaleString("ru-RU") }}</b>
        <p v-if="item.moment">Важный момент · {{ item.moment }}</p>
        <p v-if="item.wish">Моё желание · {{ item.wish }}</p>
        <p v-if="item.step">Шаг · {{ item.step }}</p>
        <p v-for="(label,key) in scores" :key="key"><span v-if="item[key]">{{ label }} · {{ item[key] }}/5</span></p>
        <p>{{ item.notes }}</p>
        <button v-if="item.step && canTransfer" class="link" @click="emit('step',item.step)">Только шаг в черновик цели</button>
        <button v-if="item.step && !filled" class="link" @click="review(item.step)">Осмыслить этот шаг</button>
        <button v-if="removing!==item.id" class="link" @click="removing=item.id">Удалить размышление</button>
        <template v-else>
          <p>Удалить запись из аккаунта? Созданные цели останутся.</p>
          <button :disabled="busy" @click="removing=''">Отмена</button>
          <button :disabled="busy" @click="remove(item.id)">Подтвердить удаление</button>
        </template>
      </div>
    </template>
  </section>
</template>
<script setup lang="ts">
import { ref, computed } from "vue";
import { send } from "../api/client";
defineProps<{canTransfer:boolean}>();
const emit=defineEmits<{step:[step:string]}>();
const demo=import.meta.env.MODE==="demo";
const scores={interest:"Интерес",meaning:"Смысл",energy:"Энергия после дела"};
type Draft = {moment:string;wish:string;step:string;notes:string} & Record<keyof typeof scores,number|null>;
type Entry = Draft & {id:string;createdAt:string};
const empty=():Draft=>({moment:"",wish:"",step:"",notes:"",interest:null,meaning:null,energy:null});
const draft=ref(empty()), entries=ref<Entry[]>();
const filled=computed(()=>Object.values(draft.value).some(x=>typeof x==="string"?x.trim():x!=null));
const busy=ref(false), open=ref(false), message=ref(""), removing=ref("");
const path="/api/reflections";
const form=ref<HTMLFormElement>();
function review(step:string){
  draft.value.step=step;
  form.value?.querySelector("select")?.focus();
}
function toggle(){
  open.value=!open.value;
  draft.value=empty();
  entries.value=undefined;
  removing.value=message.value="";
}
async function run(action:()=>Promise<void>){
  if(busy.value)return;
  busy.value=true;
  message.value="";
  try{ await action(); }
  catch(e){message.value=(e as Error).message;}
  finally{busy.value=false;}
}
function save(){
  return run(async()=>{
    const saved=await send<Pick<Entry,"id"|"createdAt">>(path,{method:"POST",body:JSON.stringify(draft.value)});
    if(!saved)throw new Error("Нет ответа сервера.");
    entries.value?.unshift({...draft.value,...saved});
    draft.value=empty();
    message.value="Размышление сохранено в аккаунте.";
  });
}
function load(){
  return run(async()=>{entries.value=await send<Entry[]>(path,{cache:"no-store"}) ?? [];});
}
function remove(id:string){
  return run(async()=>{
    await send(path+"/"+id,{method:"DELETE"});
    entries.value=entries.value?.filter(x=>x.id!==id);
    removing.value="";
    message.value="Размышление удалено.";
  });
}
</script>
<style scoped>
.direction { grid-column:1/-1; padding:14px; border:1px solid var(--line); border-radius:18px; overflow-wrap:anywhere; }
fieldset { padding:0; margin:0; min-width:0; border:0; }
label { display:block; margin:14px 0; }
button { min-height:44px; padding:8px; }
.reflection { padding:16px 0; border-top:1px solid var(--line); white-space:pre-wrap; }
</style>
