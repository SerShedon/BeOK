import { ref } from "vue";
import Keycloak from "keycloak-js";

const enabled = import.meta.env.MODE !== "demo" && (import.meta.env.VITE_AUTH_ENABLED ?? "true") !== "false";

const keycloak = new Keycloak({
  url: import.meta.env.VITE_KEYCLOAK_URL ?? "http://localhost:8080",
  realm: import.meta.env.VITE_KEYCLOAK_REALM ?? "beok",
  clientId: import.meta.env.VITE_KEYCLOAK_CLIENT_ID ?? "beok-frontend",
});

/**
 * Reactive authentication state shared by the SPA.
 * `enabled` stays false when the app runs without Keycloak (local dev/tests).
 */
export const authEnabled = enabled;
export const authReady = ref(false);
export const currentUsername = ref<string | null>(null);
export const authError = ref<string | null>(null);

/**
 * Initializes the OIDC session. With `login-required` the browser is redirected to the
 * Keycloak login page when there is no session yet, so the promise only resolves after the
 * user comes back authenticated.
 */
export async function initializeAuth(): Promise<void> {
  if (!enabled) {
    authReady.value = true;
    return;
  }

  try {
    const authenticated = await keycloak.init({
      onLoad: "login-required",
      pkceMethod: "S256",
      checkLoginIframe: false,
    });

    if (!authenticated) {
      return;
    }

    currentUsername.value = keycloak.tokenParsed?.preferred_username ?? "user";
    authReady.value = true;
    authError.value = null;

    keycloak.onTokenExpired = () => {
      void keycloak.updateToken(30).catch(() => keycloak.login());
    };
  } catch {
    authError.value = "Не удалось подключиться к сервису входа. Обновите страницу позже.";
  }
}

/**
 * Returns a valid access token for API requests, refreshing it silently when close to expiry.
 */
export async function getAccessToken(forceRefresh = false): Promise<string | null> {
  if (!enabled) return null;

  try {
    await keycloak.updateToken(forceRefresh ? -1 : 30);
    return keycloak.token ?? null;
  } catch {
    return keycloak.token ?? null;
  }
}

export function assessmentDraftKey(): string | null {
  return profileStorageKey("assessment:v1");
}

export function profileStorageKey(name: string): string | null {
  const prefix = "beok:" + name + ":";
  if (import.meta.env.MODE === "demo") {
    return prefix + "demo:" + (new URLSearchParams(location.search).get("profile") || "empty");
  }
  if (!enabled) return prefix + "local";
  const claims = keycloak.tokenParsed;
  return claims?.sub ? prefix + JSON.stringify([claims.iss, claims.sub]) : null;
}

export function logout(): void {
  const key = assessmentDraftKey();
  try { if (key) { sessionStorage.removeItem(key); sessionStorage.removeItem(key.replace("assessment:v1", "bat12:ru-work-v1")); } } catch { /* Storage may be disabled. */ }
  if (!enabled) return;
  void keycloak.logout({ redirectUri: window.location.origin });
}
