import { createApp } from "vue";
import { createPinia } from "pinia";
import App from "./App.vue";
import { initializeAuth } from "./auth/keycloak";
import "./styles.css";

void initializeAuth().finally(() => {
  createApp(App).use(createPinia()).mount("#app");
});