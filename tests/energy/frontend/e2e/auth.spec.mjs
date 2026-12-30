import { test, expect } from "@playwright/test";
import { button, journalFlow } from "./helpers.mjs";

test("Keycloak login, protected journal and reload", async ({ page }) => {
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
  await button(view,"＋ Добавить цель").click();
  await view.getByLabel("Что сделать?").fill("Завершить проект");
  await view.getByLabel("Подарок себе").fill("Кино");
  await view.getByLabel("Срок").selectOption("3");
  await button(view,"Сохранить цель · +200 XP").click();
  await button(view,"✓ Выполнить · +200 XP").click();
  await expect(page.getByRole("button", { name: "＋ Добавить событие", exact: true })).toBeVisible();
  await expect(page.locator(".daily")).toBeVisible();
  await journalFlow(page);
  await page.getByLabel("Профиль demo").click();
  await expect(page.getByRole("button", { name: "Выйти" })).toBeVisible();
  await expect(page.getByRole("alert")).toHaveCount(0);
  await page.getByRole("button", { name: "Выйти" }).click();
  await expect(page.locator("#username")).toBeVisible({ timeout: 15000 });
});
