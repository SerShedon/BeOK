import { execFileSync } from "node:child_process";
import { resolve } from "node:path";
import { randomUUID } from "node:crypto";
import { mkdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { setTimeout as sleep } from "node:timers/promises";

const project = "beok-test-" + randomUUID();
const env = { ...process.env, E2E_PROJECT: project, BEOK_E2E_AUTH: "1" };
const cachedApi = process.env.E2E_API_IMAGE;
const options = { env, stdio: "inherit" };
const compose = (...args) => execFileSync("docker", [
  "compose", "-p", project, "-f", "../../../../compose.yaml", "-f", "compose.yaml",
  ...(cachedApi ? ["-f", "cached-api.yaml"] : []), ...args,
], options);

const realmDir = ".runtime/" + project + "/realm";
mkdirSync(realmDir, { recursive: true });
const realm = readFileSync("../../../../keycloak/realm/beok-realm.json", "utf8");
writeFileSync(realmDir + "/beok-realm.json", realm.replaceAll(":4173", ":14173"));

try {
  // Reuse installed dependencies and run the actual proxy in Compose.
  execFileSync(process.execPath, [
    "node_modules/vite/bin/vite.js", "build", "--outDir", resolve(".runtime", project, "dist"),
  ], {
    cwd: "../../../../src/energy/frontend",
    stdio: "inherit",
    env: {
      ...env,
      VITE_AUTH_ENABLED: "true",
      VITE_KEYCLOAK_URL: "http://127.0.0.1:18080",
      VITE_KEYCLOAK_REALM: "beok",
      VITE_KEYCLOAK_CLIENT_ID: "beok-frontend",
    },
  });
  compose("up", cachedApi ? "--no-build" : "--build", "--wait", "--wait-timeout", "180", "beok");
  const discovery = "http://127.0.0.1:18080/realms/beok/.well-known/openid-configuration";
  for (let attempt = 0; ; attempt++) {
    // Keep Node alive during discovery even if fetch unrefs its socket.
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 3000);
    try {
      const response = await fetch(discovery, { signal: controller.signal }).catch(() => null);
      await response?.body?.cancel();
      if (response?.ok) break;
      if (attempt >= 60) throw Error("Keycloak realm did not start");
    } finally {
      clearTimeout(timer);
    }
    await sleep(1000);
  }
  execFileSync(process.execPath, ["node_modules/@playwright/test/cli.js", "test"], options);
} finally {
  // Only this run's random project, including its disposable PostgreSQL volume.
  compose("down", "--volumes");
  rmSync(resolve(".runtime", project), { recursive: true, force: true });
}
