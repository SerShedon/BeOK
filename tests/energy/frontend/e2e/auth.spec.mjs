import { test, expect } from "@playwright/test";
import { journalFlow } from "./helpers.mjs";

test("Keycloak login, protected journal and reload", async ({ page }) => {
  await page.goto("/");

  await page.waitForURL("http://127.0.0.1:18080/realms/beok/**");
  await page.locator("#username").fill("demo");
  await page.locator("#password").fill("demo");
  await page.locator("#kc-login").click();
  await expect(page.getByLabel("Профиль demo")).toBeVisible();
  await expect(page.getByRole("button", { name: "＋ Добавить событие", exact: true })).toBeVisible();
  await expect(page.getByRole("link", { name: "Классика v1" })).toBeVisible();
  await journalFlow(page, true);
  await page.getByLabel("Профиль demo").click();
  await expect(page.getByRole("button", { name: "Выйти" })).toBeVisible();
  await expect(page.getByRole("alert")).toHaveCount(0);
  await page.getByRole("button", { name: "Выйти" }).click();
  await expect(page.locator("#username")).toBeVisible({ timeout: 15000 });
});
