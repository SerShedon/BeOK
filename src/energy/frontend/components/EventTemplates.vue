<template>
  <details @toggle="load">
    <summary>Мои шаблоны</summary>
    <p v-if="!items.length && !busy && !error">Заполните форму и нажмите «Сохранить как шаблон».</p>
    <div v-for="item in items" :key="item.id" class="template">
      <b>{{ item.type }}</b>
      <small>{{ item.context }} · {{ item.kind === "restorer" ? "Даёт силы" : "Забирает силы" }} · {{ item.impact }}/5</small>
      <button type="button" class="link" :disabled="busy" @click="emit('apply', item)">Подставить</button>
      <button v-if="removing !== item.id" type="button" class="link" @click="removing=item.id">Удалить шаблон</button>
      <template v-else>
        <button type="button" :disabled="busy" @click="remove(item.id)">Подтвердить удаление</button>
        <button type="button" @click="removing=''">Отмена</button>
      </template>
    </div>
    <p v-if="error" role="alert">{{ error }}</p>
  </details>
</template>
<script setup lang="ts">
import { ref } from "vue";
import { send } from "../api/client";
import type { CreateEnergyEventPayload } from "../api/types";
const emit = defineEmits<{apply:[item:CreateEnergyEventPayload]}>();
const items=ref<(CreateEnergyEventPayload & {id:string})[]>([]);
const busy=ref(false), error=ref(""), removing=ref("");
async function load(event:Event) {
  if (!(event.target as HTMLDetailsElement).open || busy.value) return;
  busy.value=true;
  error.value="";
  try { items.value=await send<typeof items.value>("/api/event-templates") ?? []; }
  catch(e){ error.value=(e as Error).message; }
  finally { busy.value=false; }
}
async function remove(id:string){
  busy.value=true;
  error.value="";
  try {
    await send("/api/event-templates/"+id,{method:"DELETE"});
    items.value=items.value.filter(item=>item.id!==id);
  } catch(e){ error.value=(e as Error).message; }
  finally { busy.value=false; }
}
</script>
<style scoped>
details { margin: 12px 0; }
.template { padding: 10px 0; overflow-wrap:anywhere; border-bottom:1px solid var(--line); }
small { display:block; }
button { min-height:44px; margin-right:12px; }
</style>
