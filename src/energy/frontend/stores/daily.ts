import { computed, ref } from "vue";
import { defineStore } from "pinia";
import { empty, requestDay, requestQuest, type Command, type Answers, type Daily, type Quest } from "../v2/day";

export const useDailyStore = defineStore("daily", () => {
  let reloadPending = false;
  const data = ref<Daily>();
  const current = computed(()=>data.value?.current);
  const draft = ref(empty());
  const editing = ref(false);
  const walkEdited = ref(false);
  const busy = ref(false);
  const error = ref("");

  function reset() {
    editing.value = !current.value;
    walkEdited.value = false;
    draft.value = current.value ? { ...current.value, walk: data.value!.recentWalk } : empty();
  }
  async function sync(input?: Answers, renew = false, command?: Command) {
    if (busy.value) {
      if (!input) reloadPending = true;
      return;
    }
    busy.value = true;
    error.value = "";
    try {
      const fresh = command ? await requestQuest(data.value!,command) : await requestDay(data.value, input, renew);
      if (!fresh) throw new Error("Нет ответа сервера.");
      data.value = fresh;
      reset();
    } catch(e){ error.value = (e as Error).message; }
    finally {
      busy.value = false;
      if (reloadPending) {
        reloadPending = false;
        await load();
      }
    }
  }
  function load(){ return sync(); }
  function save(input: Answers, renew = false){
    const walk = !renew && data.value?.recentWalk == null && current.value ? current.value.walk : input.walk;
    return sync({...input,walk},renew);
  }
  function rate(key: "mood"|"energy", n:number){
    const value = draft.value[key]===n ? null : n;
    if(editing.value) draft.value[key]=value;
    else if(current.value) return save({...current.value,[key]:value});
  }
  function completed(key:Quest){ return key==="walk" ? data.value?.recentWalk : current.value?.[key]; }
  function toggle(key: Quest){
    if(!current.value)return;
    return save({...current.value,[key]:!completed(key)},key==="walk");
  }

  function change(command:Command){ return sync(undefined,false,command); }
  return { change, data, current, draft, editing, walkEdited, busy, error, reset, load, save, rate, completed, toggle };
});
