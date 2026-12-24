import { defineConfig } from "@playwright/test";

const baseURL = "http://127.0.0.1:5201";
export default defineConfig({
  testMatch: "visual.spec.mjs",
  outputDir: "test-results/visual",
  reporter: "list",
  updateSnapshots: "none",
  use: { baseURL, locale: "ru-RU", timezoneId: "UTC", reducedMotion: "reduce" },
  webServer: {
    cwd: "../../../../src/energy/frontend",
    command: "npm exec --offline -- vite build --mode demo --outDir node_modules/.visual && npm exec --offline -- vite preview --outDir node_modules/.visual --host 127.0.0.1 --port 5201 --strictPort",
    url: baseURL,
    reuseExistingServer: false,
  },
});
