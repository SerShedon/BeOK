<template>
    <details v-if="authEnabled && currentUsername" class="account">
      <summary :aria-label="'Профиль ' + currentUsername">{{ currentUsername[0]?.toUpperCase() }}</summary>
      <div>{{ currentUsername }}<button @click="logout">Выйти</button></div>
    </details>
</template>
<script setup lang="ts">
import { authEnabled, currentUsername, logout } from "../auth/keycloak";
</script>
