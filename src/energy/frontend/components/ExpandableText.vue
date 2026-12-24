<template>
  <span class="expandable">{{ expanded || !long ? text : preview }}</span>
  <button v-if="long" class="expand" type="button" :aria-expanded="expanded" @click="expanded = !expanded">
    {{ expanded ? "Свернуть" : "Читать полностью" }}
  </button>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";

const props = withDefaults(defineProps<{ text: string; limit?: number }>(), { limit: 80 });
const expanded = ref(false);
const characters = computed(() => Array.from(props.text));
const long = computed(() => characters.value.length > props.limit);
const preview = computed(() => characters.value.slice(0, props.limit).join("").trimEnd() + "…");
</script>
