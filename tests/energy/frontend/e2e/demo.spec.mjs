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
    for (const section of ["Сегодня", "Журнал", "Неделя", "План", "О себе"]) {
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

test("context → reassessment → journal → plan → consultation and emergency", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "О себе").click();
  await button(page, "Посмотреть факторы").click();
  await expect(page.getByRole("alert")).toContainText("неполный");
  const select = async values => {
    const controls = page.locator("main form fieldset");
    await expect(controls).toHaveCount(values.length);
    for (const [i, value] of values.entries()) await controls.nth(i).getByRole("radio").nth(value).click();
  };
  for (const values of [[3, 0, 1, 1], [0, 3, 1, 1]]) {
    await select([1, 3, 2, 1, 0]);
    await button(page, "Посмотреть факторы").click();
    await page.getByText("Сон · 5–7 дней", { exact: true }).click();
    await expect(page.getByText(/Освободите немного времени/)).toBeVisible();
    await button(page, "Сохранить оценку").click();
    await expect(page.getByRole("alert")).toContainText("неполный");
    await select(values);
    await expect(page.getByText("Ответы · 9 из 9")).toBeVisible();
    await button(page, "Сохранить оценку").click();
    await expect(page.getByText(/Ориентировочный риск · средний/)).toBeVisible();
    if (values[0]) await button(page, "Пройти ещё раз").click();
  }
  await page.reload();
  await button(page, "О себе").click();
  await expect(page.locator("p").filter({ hasText: "Эмоции" })).toHaveText("Эмоции · Ни разу · улучшение");
  await expect(page.locator("p").filter({ hasText: "Внимание" })).toHaveText("Внимание · 5–7 дней · ухудшение");
  await page.getByText("История оценок · 2").click();
  await button(page, "Журнал").click();
  await expect(page.getByRole("article").first()).toBeVisible();
  await button(page, "План").click();
  await expect(button(page, "Заменить план")).toBeVisible();
  await button(page, "О себе").click();
  await page.getByText(/Когда обращаться/).click();
  await page.getByText("Подготовиться к консультации").click();
  await expect(page.getByText(/анализы крови/)).toBeHidden();
  await page.getByLabel(/Необъяснимая усталость/).check();
  await expect(page.getByRole("alert")).toContainText("в ближайшее время");
  await expect(page.getByText(/Только врач/)).toBeVisible();
  await page.getByLabel(/тяжело дышать/).check();
  await expect(page.getByRole("alert")).toContainText("Немедленно");
  await expect(page.getByText(/анализы крови/)).toBeHidden();
  await button(page, "Неделя").click();
  await expect(page.getByRole("link", { name: "112" })).toBeVisible();
  await expect(page.getByText("События по дням")).toBeHidden();
  await page.getByLabel(/тяжесть в груди/).check();
  await page.getByLabel(/тяжело дышать/).uncheck();
  await expect(page.getByRole("alert")).toContainText("Немедленно");
  await page.getByLabel(/тяжесть в груди/).uncheck();
  await expect(page.getByText("События по дням")).toBeVisible();
});

test("single tap, keyboard, draft isolation and second step resume", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  const open = async profile => {
    await openProfile(page, profile);
    await button(page, "О себе").click();
    await expect(page.getByRole("progressbar")).toBeVisible();
  };
  await open("edge");
  const radios = page.getByRole("radio");
  await expect(page.getByRole("radio", { checked: true })).toHaveCount(0);
  const boxes = await radios.evaluateAll(nodes => nodes.map(node => node.getBoundingClientRect().y));
  expect(boxes[0]).toEqual(boxes[1]);
  expect(boxes[2]).toBeGreaterThan(boxes[1]);
  const y = await page.evaluate(() => scrollY);
  await radios.first().click();
  expect(await page.evaluate(() => scrollY)).toEqual(y);
  await radios.first().press("ArrowRight");
  await expect(radios.nth(1)).toBeChecked();
  await expect(page.getByText("Ответы · 1 из 9")).toBeVisible();
  await open("empty");
  await expect(page.getByText("Ответы · 0 из 9")).toBeVisible();
  await open("edge");
  await expect(radios.nth(1)).toBeChecked();
  for (const i of [4, 8, 12, 16]) await radios.nth(i).click();
  await button(page, "Посмотреть факторы").click();
  await expect(radios).toHaveCount(16);
  await radios.first().click();
  await page.reload();
  await button(page, "О себе").click();
  await expect(page.getByText("Ответы · 6 из 9")).toBeVisible();
  await expect(radios.first()).toBeChecked();
  await expect(page.getByText("Карта факторов")).toBeVisible();
  await button(page, "Очистить ответы").click();
  await expect(page.getByText("Ответы · 0 из 9")).toBeVisible();
});
