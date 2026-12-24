import { test, expect } from "@playwright/test";
import { journalFlow } from "./helpers.mjs";

test("Keycloak login, protected journal and reload", async ({ page }) => {
  await page.goto("/");
  await page.waitForURL("http://127.0.0.1:18080/realms/beok/**");
  await page.locator("#username").fill("demo");
  await page.locator("#password").fill("demo");
  await page.locator("#kc-login").click();
  await expect(page.getByLabel("Профиль demo")).toBeVisible();
  await expect(page.getByText("С чего начнём?")).toBeVisible();
  await journalFlow(page);
  await expect(page.getByRole("alert")).toHaveCount(0);
});
