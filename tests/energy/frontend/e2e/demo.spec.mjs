import { test, expect } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";
import { button, openProfile, journalFlow } from "./helpers.mjs";

test("empty week → journal → reload → delete", async ({ page }) => {
  await openProfile(page, "empty");
  await button(page, "Неделя").click();
  await expect(page.getByText("За эти семь дней записей пока нет")).toBeVisible();
  await journalFlow(page);
});

test("create a plan and reduce load after check-in", async ({ page }) => {
  await openProfile(page, "start");
  await button(page, "Создать план").click();
  const form = page.getByRole("dialog");
  await form.getByLabel("Цель восстановления").fill("Оставить силы на вечер");
  await form.getByLabel("Критерий прогресса").fill("Закончить работу вовремя три раза за неделю");
  await form.getByLabel(/Приоритеты недели/).fill("Важная задача\nПерерыв между встречами");
  await form.getByLabel(/Короткие практики/).fill("Прогулка\nЧтение");
  await button(form, "Сохранить план").click();
  await expect(form).toBeHidden();
  await button(page, "Отметить состояние").click();
  await form.getByLabel("Было ощущение перегруза").check();
  await button(form, "Отметить состояние").click();
  await expect(form).toBeHidden();
  await page.reload();
  await button(page, "План").click();
  await expect(page.getByText(/Нагрузка снижена/)).toBeVisible();
  await expect(page.getByText("Нагрузка · 4")).toBeVisible();
});

test("history, keyboard and validation after a failed save", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "Журнал").click();
  await expect(page.getByRole("article")).toHaveCount(12);
  await button(page, "Показать ещё").press("Enter");
  await expect(page.getByRole("article")).toHaveCount(24);
  await button(page, "＋ Добавить событие").click();
  const dialog = page.getByRole("dialog");
  await dialog.getByLabel("Что произошло").fill("Я".repeat(501));
  await dialog.getByLabel("Контекст").fill("Перерыв");
  await button(dialog, "Сохранить событие").click();
  await expect(dialog.getByRole("status").filter({ hasText: /500/ })).toBeVisible();
  await expect(dialog.getByLabel("Контекст")).toHaveValue("Перерыв");
  await page.keyboard.press("Escape");
  await expect(button(page, "＋ Добавить событие")).toBeFocused();
});

for (const width of [375, 1280]) {
  test("layout and accessibility at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await openProfile(page, "edge");
    const expand = button(page, "Читать полностью").first();
    await expand.press("Enter");
    await expect(page.getByText("Я".repeat(500), { exact: true }).first()).toBeVisible();
    for (const section of ["Сегодня", "Журнал", "Неделя", "План"]) {
      await button(page, section).click();
      await expect(page.getByRole("heading", { name: section, exact: true })).toBeVisible();
      if (section === "Неделя") {
        const days = page.getByRole("group", { name: "Количество записей за день" }).getByRole("button");
        await expect(days).toHaveCount(7);
        await days.last().click();
        await expect(days.last()).toHaveAttribute("aria-pressed", "true");
        await expect(page.getByRole("region", { name: "Что влияет на вашу энергию" })).toBeVisible();
      }
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
      const result = await new AxeBuilder({ page }).withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]).analyze();
      expect.soft(result.violations.map(v => [v.id, v.nodes.map(n => n.target)]), section).toEqual([]);
    }
  });
}

for (const [profile, energy] of [["busy", 2], ["recovery", 5]]) {
  test("current state in " + profile, async ({ page }) => {
    await openProfile(page, profile);
    await expect(page.getByText(new RegExp("Энергия " + energy + "/5"))).toBeVisible();
    await button(page, "Посмотреть план").click();
    await expect(page.getByText(profile === "busy" ? /Нагрузка снижена/ : /без увеличения нагрузки/)).toBeVisible();
  });
}
