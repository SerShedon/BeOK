<template>
  <div class="repeat-days" role="group" aria-label="Дни повтора">
    <button v-for="(name, i) in days" :key="name" type="button" :disabled="disabled"
      :aria-pressed="!!(mask & bit(i))" @click="emit('select', mask ^ bit(i))">{{ name }}</button>
  </div>
</template>
<script setup lang="ts">
defineProps<{ mask: number; disabled: boolean }>();
const emit = defineEmits<{ select: [mask: number] }>();
const days = ["Пн","Вт","Ср","Чт","Пт","Сб","Вс"];
const bit = (index: number) => 1 << ((index + 1) % 7);
</script>
<style scoped>
.repeat-days { display: flex; flex-wrap: wrap; gap: 4px; margin: 8px 0; }
button { min-height: 44px; min-width: 40px; border-radius: 12px; border: 1px solid #587581; }
button[aria-pressed=true] { background: #99ebce; color: #102732; }
</style>
