import { defineConfig } from "@playwright/test";

const auth = process.env.BEOK_E2E_AUTH === "1";
const port = Number(process.env.BEOK_TEST_PORT || 15200);
const baseURL = auth ? "http://127.0.0.1:14173" : `http://127.0.0.1:${port}`;

export default defineConfig({
  testMatch: auth ? "auth.spec.mjs" : "demo.spec.mjs",
  outputDir: auth ? "test-results/auth" : "test-results/demo",
  workers: 1,
  timeout: 45000,
  forbidOnly: !!process.env.CI,
  reporter: "list",
  use: {
    baseURL,
    locale: "ru-RU",
    timezoneId: "UTC",
    reducedMotion: "reduce",
    viewport: { width: 1280, height: 800 },
    trace: auth ? "off" : "retain-on-failure",
  },
  webServer: auth ? undefined : {
    env: { BEOK_BROWSER_TESTS: "1" },
    cwd: "../../../../src/energy/frontend",
    command: `npm exec --offline -- vite build --mode demo --outDir ../../../tools/energy-demo/obj/browser-tests-${port} && dotnet run -c ${port === 15200 ? "Release" : "Browser" + port} --project ../../../tools/energy-demo --no-launch-profile`,
    url: baseURL,
    reuseExistingServer: false,
    timeout: 180000,
    stdout: "pipe",
  },
});
