<template>
  <section class="guide">
    <button :aria-expanded="open" @click="open = !open">Когда обращаться за помощью {{ open ? '−' : '＋' }}</button>
    <div v-if="emergency" role="alert" class="urgent">
      <strong>Немедленно вызовите экстренную помощь.</strong>
      В России звоните <a href="tel:112">112</a>, в других странах — по местному экстренному номеру.
      Не ждите результата опроса. Не садитесь за руль.
    </div>
    <div v-show="open">
      <p>Отметьте подходящие признаки. Список неполный. Ответы остаются в этой вкладке до перезагрузки.</p>
      <label><input v-model="breath" type="checkbox"> Сейчас тяжело дышать, трудно произнести слова</label>
      <label><input v-model="chest" type="checkbox"> Сейчас чувствую сдавление или тяжесть в груди</label>
      <template v-if="!emergency">
        <label><input v-model="fatigue" type="checkbox"> Необъяснимая усталость держится несколько недель</label>
        <label><input v-model="impact" type="checkbox"> Усталость мешает обычным делам</label>
        <p v-if="fatigue || impact" role="alert">Запишитесь к врачу в ближайшее время. Не откладывайте обращение до окончания плана.</p>
        <details>
          <summary>Подготовиться к консультации</summary>
          <ul>
            <li v-if="fatigue">Необъяснимая усталость несколько недель. Когда началась и как меняется?</li>
            <li v-if="impact">Усталость мешает обычным делам. Приведите пример.</li>
            <li>Какие ещё симптомы вы замечаете? Как давно и как часто?</li>
            <li>Как вы спите? Какие лекарства принимаете?</li>
            <li>Что может объяснять симптомы? Когда обратиться повторно?</li>
          </ul>
          <p v-if="fatigue">Спросите, есть ли смысл обсудить анализы крови для проверки на анемию, оценки уровня сахара или функции щитовидной железы.
            <strong>Только врач решает, какие анализы назначить, и интерпретирует результаты.</strong>
          </p>
        </details>
      </template>
    </div>
  </section>
</template>

<script setup lang="ts">
import { ref, watchEffect } from "vue";

const emergency = defineModel<boolean>("emergency", { required: true });
const open = ref(false);
const breath = ref(false);
const chest = ref(false);
const fatigue = ref(false);
const impact = ref(false);
watchEffect(() => { emergency.value = breath.value || chest.value; });
</script>

<style scoped>
.guide { margin: 0 auto 20px; max-width: 680px; background: var(--soft); padding: 8px 20px; border-radius: var(--radius); }
label, summary { display: block; padding: 10px 0; }
summary { display: list-item; font-weight: 600; }
.urgent { padding: 16px; background: var(--peach); border-left: 4px solid var(--loss); }
.urgent strong { display: block; }
a { color: inherit; font-weight: bold; }
</style>
