import { test, expect } from "@playwright/test";
import { button, journalFlow } from "./helpers.mjs";

test("Keycloak login, protected journal and reload", async ({ page }) => {
  test.setTimeout(120000);
  await page.goto("/");

  await page.waitForURL("http://127.0.0.1:18080/realms/beok/**");
  await page.locator("#username").fill("demo");
  await page.locator("#password").fill("demo");
  await page.locator("#kc-login").click();
  await expect(page.getByLabel("Профиль demo")).toBeVisible();
  const view = page.locator(".daily");
  await button(view,"Хорошо").click();
  await button(view,"Энергия 4 из 5").click();
  await button(view,"15+ тыс.").click();
  await button(view,"Показать бафы и дебафы").click();
  await button(view.locator(".quest").first(),"Готово").click();
  // Earn access through actual HTTP writes and the UI, including the weekly unlock.
  for (let i=0; i<33; i++) {
    const weekly=i>=28;
    const xp=weekly?30:10;
    await button(view,"＋ Добавить цель").click();
    await view.getByLabel("Что сделать?").fill("Задача "+i);
    await view.getByLabel("Подарок себе").fill("Кино");
    if(weekly) await view.getByLabel("Срок").selectOption("1");
    await button(view,"Сохранить цель · +"+xp+" XP").click();
    await button(view,"✓ Выполнить · +"+xp+" XP").click();
    await button(view,"Подарки (1)").click();
    await button(view,"Подарил себе").click();
    await expect(button(view,"Подарил себе")).toHaveCount(0);
  }
  await expect(page.getByRole("button", { name: "＋ Добавить событие", exact: true })).toBeVisible();
  await expect(page.locator(".daily")).toBeVisible();
  await journalFlow(page);
  await page.getByLabel("Профиль demo").click();
  await expect(page.getByRole("button", { name: "Выйти" })).toBeVisible();
  await expect(page.getByRole("alert")).toHaveCount(0);
  await page.getByRole("button", { name: "Выйти" }).click();
  await expect(page.locator("#username")).toBeVisible({ timeout: 15000 });
});
