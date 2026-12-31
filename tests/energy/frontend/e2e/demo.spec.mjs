import { test, expect } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";
import { button, openProfile, journalFlow } from "./helpers.mjs";

test("empty week → journal → reload → delete", async ({ page }) => {
  await openProfile(page, "unlocked");
  await button(page, "Аналитика").click();
  await expect(page.getByText("За эти семь дней записей пока нет")).toBeVisible();
  await expect(page.locator(".effect-day")).toHaveCount(7);
  await journalFlow(page);
});

test("mobile journal keeps a rejected deletion and blocks duplicate requests", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "start");
  await button(page, "Дневник").click();
  const row = page.locator(".journal-item").first();
  const title = await row.locator("strong").innerText();
  await row.getByRole("button", { name: /Действия с записью/ }).click();
  await row.getByRole("button", { name: /Удалить запись/ }).click();
  const dialog = page.getByRole("dialog");
  await expect(dialog).toContainText(title);
  expect(await dialog.evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
  const requests = [];
  let release;
  const pending = new Promise(resolve => { release = resolve; });
  await page.route("**/api/energy-events/*", async route => {
    requests.push(route.request().url());
    await pending;
    await route.fulfill({ status: 503 });
  });
  const confirm = button(dialog, "Удалить запись");
  await confirm.click();
  await expect(button(dialog, "Удаляем…")).toBeDisabled();
  await page.keyboard.press("Escape");
  await expect(dialog).toBeVisible();
  release();
  await expect(dialog.getByRole("alert")).toBeVisible();
  expect(requests).toHaveLength(1);
  await confirm.click();
  await expect(dialog.getByRole("alert")).toBeVisible();
  expect(requests).toEqual([requests[0], requests[0]]);
  await button(dialog, "Отмена").click();
  await expect(row).toContainText(title);
});

for (const width of [375, 1280]) {
  test("weekly effects at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await openProfile(page, "start");
    await button(page, "Аналитика").click();
    const days = page.locator(".effect-day");
    await expect(days).toHaveCount(7);
    await expect(days.nth(1)).toContainText("+ Дальний путь");
    await expect(days.nth(1)).toContainText("− Лимит экрана");
    await expect(days.last()).toContainText("Нет отметки");
    expect(await page.locator(".effect-week").evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
    expect((await new AxeBuilder({ page }).include(".effect-week").analyze()).violations).toEqual([]);
  });
}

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
  await button(page, "План").click();
  const history = page.getByRole("region", { name: "История восстановления" });
  await expect(history.getByText(/После первой отметки/)).toBeVisible();
  await button(page, "Отметить состояние").click();
  await form.getByLabel("Было ощущение перегруза").check();
  await button(form, "Отметить состояние").click();
  await expect(form).toBeHidden();
  await page.reload();
  await button(page, "План").click();
  await expect(page.getByText("Нагрузка · 6")).toBeVisible();
  await button(page, "Упростить план на сегодня").click();
  await page.getByLabel("Важная задача").uncheck();
  await button(page, "Сохранить на сегодня").click();
  await expect(page.getByText("Упрощено до конца дня")).toBeVisible();
  await page.reload();
  await button(page, "План").click();
  await expect(page.getByLabel("Важная задача")).toHaveCount(0);
  await expect(page.getByLabel("Перерыв между встречами")).toBeVisible();
  await expect(page.getByText("Нагрузка · 4")).toBeVisible();
  await expect(history.getByText(/Перегруз/)).toBeVisible();
  await button(page, "Вернуть все шаги").click();
  await expect(page.getByLabel("Важная задача")).toBeVisible();
  await button(page, "Отметить состояние").click();
  await form.getByLabel("Энергия сегодня").press("End");
  await form.getByLabel("Стресс сегодня").press("Home");
  await button(form, "Отметить состояние").click();
  await expect(history.locator("tbody")).toHaveCount(2);
  await expect(history.locator("tbody").first().locator("tr").first().locator("td")).toHaveText(["5", "1", "6"]);
  await expect(history.locator("tbody").last().locator("tr").first().locator("td").last()).toHaveText("6");
});

test("history, keyboard and validation after a failed save", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "Дневник").click();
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
    await expect(page.locator("nav button").last()).toHaveText("Аналитика");
    for (const section of ["Сегодня", "Дневник", "План", "Опросы", "Аналитика"]) {
      await button(page, section).click();
      await expect(page.getByRole("heading", { name: ({ "План": "План восстановления" })[section] ?? section, exact: true })).toBeVisible();
      if (section === "Аналитика") {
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
    await button(page, "К шагам плана →").click();
    await expect(page.getByText(profile === "busy" ? /Можно упростить/ : /без увеличения нагрузки/)).toBeVisible();
  });
}

test("context → reassessment → journal → plan", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "Опросы").click();
  await button(page, "Посмотреть факторы").click();
  await expect(page.getByRole("alert")).toContainText("неполный");
  const select = async values => {
    const controls = page.locator("main:visible form:visible fieldset");
    await expect(controls).toHaveCount(values.length);
    for (const [i, value] of values.entries()) await controls.nth(i).getByRole("radio").nth(value).click();
  };
  for (const values of [[3, 0, 1, 1], [0, 3, 1, 1]]) {
    await select([1, 3, 2, 1, 0]);
    await button(page, "Посмотреть факторы").click();
    await expect(page.getByRole("heading", { name: "Карта факторов" })).toBeFocused();
    await expect(page.getByText("Сон · 5–7 дней", { exact: true })).toBeInViewport();
    await page.getByText("Сон · 5–7 дней", { exact: true }).click();
    await expect(page.getByText(/Освободите немного времени/)).toBeVisible();
    await button(page, "Сохранить оценку").click();
    await expect(page.getByRole("alert")).toContainText("неполный");
    await select(values);
    await expect(page.getByText("Ответы · 9 из 9")).toBeVisible();
    await button(page, "Сохранить оценку").click();
    await expect(page.getByText("Самочувствие за неделю")).toBeVisible();
    if (values[0]) await button(page, "Пройти ещё раз").click();
  }
  await page.reload();
  await button(page, "Опросы").click();
  await expect(page.locator("p").filter({ hasText: "Эмоции" })).toHaveText("Эмоции · Ни разу · улучшение");
  await expect(page.locator("p").filter({ hasText: "Внимание" })).toHaveText("Внимание · 5–7 дней · ухудшение");
  await page.getByText("История оценок · 2").click();
  await button(page, "Дневник").click();
  await expect(page.getByRole("article").first()).toBeVisible();
  await button(page, "План").click();
  await expect(button(page, "Заменить план")).toBeVisible();
  await button(page, "Опросы").click();
  await expect(page.getByText(/Когда обращаться/)).toHaveCount(0);
});

test("single tap, keyboard, draft isolation and second step resume", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  const open = async profile => {
    await openProfile(page, profile);
    await button(page, "Опросы").click();
    await expect(page.getByRole("progressbar")).toBeVisible();
  };
  await open("edge");
  await expect(page.getByText("Мне не хватало времени на самые важные дела")).toBeVisible();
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
  await open("unlocked");
  await expect(page.getByText("Ответы · 0 из 9")).toBeVisible();
  await open("edge");
  await expect(radios.nth(1)).toBeChecked();
  for (const i of [4, 8, 12, 16]) await radios.nth(i).click();
  await button(page, "Посмотреть факторы").click();
  await expect(page.getByRole("heading", { name: "Карта факторов" })).toBeFocused();
  await expect(page.getByRole("banner")).not.toBeInViewport();
  await expect(page.locator(".map summary").first()).toBeInViewport();
  await expect(radios).toHaveCount(16);
  await radios.first().click();
  await page.reload();
  await button(page, "Опросы").click();
  await expect(page.getByText("Ответы · 6 из 9")).toBeVisible();
  await expect(radios.first()).toBeChecked();
  await expect(page.getByText("Карта факторов")).toBeVisible();
  await button(page, "Очистить ответы").click();
  await expect(page.getByText("Ответы · 0 из 9")).toBeVisible();
});

test("BAT-12 mobile: resume, score and keep separate history", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "busy");
  const open = async () => {
    await button(page, "Опросы").click();
    await button(page, "Выгорание · BAT-12").click();
  };
  await open();
  const radios = page.getByRole("radio");
  await expect(radios).toHaveCount(60);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await button(page, "Сохранить BAT-12").click();
  await expect(page.getByRole("alert")).toContainText("Заполните все 12");
  await radios.first().click();
  await page.reload();
  await open();
  await expect(radios.first()).toBeChecked();
  const values = [1,1,1,2,2,3,3,3,4,5,5,5];
  for (let i = 1; i < 12; i++) await radios.nth(i * 5 + values[i] - 1).click();
  await button(page, "Сохранить BAT-12").click();
  await expect(page.getByRole("heading", { name: "2,92 из 5" })).toBeVisible();
  await expect(page.getByText("2,33", { exact: true })).toBeVisible();
  await button(page, "За неделю").click();
  await expect(page.getByText("Ответы · 0 из 9")).toBeVisible();
  await open();
  await expect(page.getByText("История BAT-12 · 1")).toBeVisible();
  await button(page, "Пройти BAT-12 ещё раз").click();
  await expect(page.getByText("Ответы · 0 из 12")).toBeVisible();
});

test("weekly ideas: separate ratings, retry, reload, replace and clear", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "month");
  await button(page, "Аналитика").click();
  const primary = page.locator(".suggestion");
  const secondary = page.locator(".other-actions article").first();
  await primary.getByText("Оценить идею").click();
  await page.route("**/api/energy-insights/feedback", route => route.fulfill({ status: 503 }), { times: 1 });
  await button(primary, "Помогло").click();
  await expect(primary.getByRole("alert")).toContainText("503");
  await button(primary, "Помогло").click();
  await expect(primary.getByText("Ваша оценка · Помогло")).toBeVisible();
  await page.getByText(/Другие идеи на неделю/).click();
  await secondary.getByText("Оценить идею").click();
  await button(secondary, "Без изменений").click();
  await expect(secondary.getByText("Ваша оценка · Без изменений")).toBeVisible();
  await page.reload();
  await button(page, "Аналитика").click();
  await primary.getByText("Ваша оценка · Помогло").click();
  await button(primary, "Стало хуже").click();
  await primary.getByText("Ваша оценка · Стало хуже").click();
  await button(primary, "Убрать оценку").click();
  await expect(primary.getByText("Оценить идею")).toBeVisible();
  await page.getByText(/Другие идеи на неделю/).click();
  await expect(secondary.getByText("Ваша оценка · Без изменений")).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
});

for (const width of [375, 1280]) {
  test("BAT history uses the previous result at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await openProfile(page, "month");
    await button(page, "Опросы").click();
    await button(page, "Выгорание · BAT-12").click();
    const card = page.locator(".bat .adjustment");
    await expect(card.getByRole("heading")).toHaveText("2,50 из 5");
    await expect(card.locator(".delta")).toHaveText(["−0,25", "−1,00", "Без изменений", "+1,00", "−1,00"]);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await page.getByText("История BAT-12 · 3").click();
    const rows = page.locator(".bat details button");
    await rows.nth(1).click();
    await expect(card.getByRole("heading")).toHaveText("2,75 из 5");
    await expect(card.locator(".baseline")).toContainText((await rows.last().innerText()).split(" · ")[0]);
    await rows.last().click();
    await expect(card.getByText(/Первое прохождение/)).toBeVisible();
    await expect(card.locator(".delta")).toHaveCount(0);
    await rows.first().click();
    await expect(card.getByRole("heading")).toHaveText("2,50 из 5");
  });
}

test("recovery history expands without losing older check-ins", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "recovery");
  await button(page, "План").click();
  const history = page.getByRole("region", { name: "История восстановления" });
  const rows = history.locator("tbody");
  await expect(rows).toHaveCount(5);
  await button(history, "Показать ещё").press("Enter");
  await expect(rows).toHaveCount(10);
  await button(history, "Показать ещё").click();
  await expect(rows).toHaveCount(14);
  await expect(rows.last().getByText(/Перегруз/)).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await button(history, "Свернуть историю").click();
  await expect(rows).toHaveCount(5);
});

test("journal search combines context, event and kind before pagination", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "Дневник").click();
  const search = page.getByRole("searchbox");
  await button(page, "Показать ещё").click();
  await search.fill("  ПОСЛЕ ОБЕДА ");
  await expect(page.getByText("Найдено · 60")).toBeVisible();
  await expect(page.getByRole("article")).toHaveCount(12);
  await page.getByLabel("Влияние на энергию").selectOption("drainer");
  await expect(page.getByText("Найдено · 30")).toBeVisible();
  await search.fill("прогулка");
  await expect(page.getByText("По этим условиям записей нет.")).toBeVisible();
  await page.getByLabel("Влияние на энергию").selectOption("restorer");
  await expect(page.getByRole("article").first()).toContainText("Прогулка");
  await button(page, "Сбросить фильтры").click();
  await expect(search).toHaveValue("");
  await expect(page.getByRole("article")).toHaveCount(12);
});

test("weekly graph opens only the selected UTC day in the journal", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "Аналитика").click();
  const day = page.getByRole("group", { name: "Количество записей за день" }).getByRole("button").nth(2);
  await day.click();
  const label = await day.getAttribute("aria-label");
  await button(page, "Записи за этот день →").click();
  await expect(page.getByRole("heading", { name: "События за день" })).toBeVisible();
  await expect(page.getByText(/ · UTC$/)).toContainText(label.split(" · ")[0].split(", ")[1]);
  const entries = page.getByRole("article");
  await expect(entries).toHaveCount(3);
  const dates = await entries.locator("time").evaluateAll(nodes => nodes.map(t => new Date(t.dateTime).toISOString().slice(0, 10)));
  expect(new Set(dates).size).toBe(1);
  await page.getByRole("searchbox").fill("после обеда");
  await expect(entries).toHaveCount(2);
  await button(page, "Все даты").click();
  await expect(page.getByText("Найдено · 60")).toBeVisible();
});

test("repeat a journal entry, cancel or edit without changing the source", async ({ page }) => {
  await openProfile(page, "recovery");
  await button(page, "Дневник").click();
  const original = page.getByRole("article").first();
  const before = await original.innerText();
  const actions = original.getByRole("button", { name: /Действия с записью/ });
  await actions.click();
  const repeat = original.getByRole("button", { name: /Повторить запись/ });
  await repeat.click();
  const form = page.getByRole("dialog", { name: "Повторить событие" });
  await expect(form.getByLabel("Что произошло")).toHaveValue("Прогулка");
  await expect(form.getByLabel("Контекст")).toHaveValue("После обеда");
  await expect(form.getByLabel("Насколько сильно?")).toHaveValue("5");
  await expect(form.getByLabel("Насколько трудно повторить?")).toHaveValue("1");
  await form.getByLabel("Что произошло").fill("Отмена");
  await page.keyboard.press("Escape");
  await expect(form).toBeHidden();
  await actions.click();
  await expect(original).toHaveText(before, { useInnerText: true });
  await actions.click();
  await repeat.click();
  await expect(form.getByLabel("Что произошло")).toHaveValue("Прогулка");
  await form.getByLabel("Что произошло").fill("Прогулка у реки");
  await button(form, "Сохранить событие").click();
  await expect(form).toBeHidden();
  await page.reload();
  await button(page, "Дневник").click();
  await expect(page.getByRole("article").first()).toContainText("Прогулка у реки");
  await expect(page.getByRole("article").nth(1)).toHaveText(before, { useInnerText: true });
  await button(page, "＋ Добавить событие").click();
  await expect(page.getByRole("dialog").getByLabel("Что произошло")).toHaveValue("");
});

test("edit preserves the original time and updates weekly insights", async ({ page }) => {
  await openProfile(page, "unlocked");
  await button(page, "Дневник").click();
  await button(page, "＋ Добавить событие").click();
  const dialog = page.getByRole("dialog");
  await dialog.getByLabel("Что произошло").fill("Работа");
  await dialog.getByLabel("Контекст").fill("Утром");
  await button(dialog, "Сохранить событие").click();
  const entry = page.getByRole("article");
  await expect(entry).toHaveCount(1);
  await page.reload();
  await button(page, "Дневник").click();
  const when = await entry.locator("time").getAttribute("datetime");
  await button(page, "Действия с записью «Работа»").click();
  await button(page, "Изменить запись «Работа»").click();
  await button(dialog, "Даёт силы").click();
  await dialog.getByLabel("Что произошло").fill("Отдых");
  await button(dialog, "Сохранить изменения").click();
  await expect(dialog).toBeHidden();
  await page.reload();
  await button(page, "Дневник").click();
  await expect(entry).toHaveCount(1);
  await expect(entry).toContainText("Отдых");
  await expect(entry.locator("time")).toHaveAttribute("datetime", when);
  await button(page, "Аналитика").click();
  await expect(page.locator(".legend")).toContainText("Дали силы 1");
});

test("weekly comparison distinguishes missing history from zero change", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  for (const profile of ["month", "start"]) {
    await openProfile(page, profile);
    await button(page, "Аналитика").click();
    await page.getByText("Сравнить две недели").click();
    const table = page.getByRole("table", { name: "Количество записей за две недели" });
    if (profile === "start") {
      await expect(page.getByText("За предыдущие семь дней записей нет.")).toBeVisible();
      await expect(table).toHaveCount(0);
    } else {
      await expect(table.locator("tbody tr")).toHaveCount(2);
      for (const row of await table.locator("tbody tr").all()) {
        const [before, now, change] = (await row.locator("td").allTextContents()).map(Number);
        expect(change).toBe(now - before);
      }
    }
  }
});

test("daily steps can be marked without a check-in and undone", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "recovery");
  await button(page, "План").click();
  const step = page.locator(".plan").getByRole("checkbox").first();
  await step.check();
  await page.getByText("Выполнено по дням").click();
  await page.reload();
  await button(page, "План").click();
  await expect(step).toBeChecked();
  await step.uncheck();
  await expect(page.getByText("Выполнено по дням")).toHaveCount(0);
  await expect(page.getByRole("alert")).toHaveCount(0);
});

test("edit keeps check-ins, old load and previous plan version", async ({ page }) => {
  await openProfile(page, "month");
  await button(page, "План").click();
  const score = page.locator("tbody").first().locator("tr").first().locator("td").last();
  const before = await score.innerText();
  await button(page, "Изменить план").click();
  await page.getByLabel("Цель восстановления").fill("Заканчивать рабочий день вовремя");
  await page.getByLabel(/Приоритеты недели/).fill("Утренний фокус");
  await button(page, "Сохранить план").click();
  await expect(page.getByRole("dialog")).toBeHidden();
  await page.reload();
  await button(page, "План").click();
  await expect(page.getByRole("heading", { name: "Заканчивать рабочий день вовремя" })).toBeVisible();
  await expect(score).toHaveText(before);
  await page.getByText(/Предыдущие версии/).click();
  await expect(page.getByText("Оставить силы на вечер", { exact: true })).toBeVisible();
});

test("finish, view history and resume a plan", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "busy");
  await button(page, "План").click();
  await button(page, "Завершить план").click();
  await button(page, "Отмена").click();
  await button(page, "Завершить план").click();
  await button(page, "Подтвердить завершение").click();
  await expect(button(page, "Создать план")).toBeVisible();
  await page.reload();
  await button(page, "План").click();
  await page.getByText(/Оставить силы на вечер · Завершён/).click();
  await expect(page.locator("tbody")).toHaveCount(5);
  await button(page, "Продолжить с изменениями").click();
  await expect(page.getByLabel("Цель восстановления")).toHaveValue("Оставить силы на вечер");
  await button(page, "Сохранить план").click();
  await expect(button(page, "Завершить план")).toBeVisible();
  await expect(page.getByText(/После первой отметки/)).toBeVisible();
});

test("history filters include older entries and reset on mobile", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "recovery");
  await button(page, "План").click();
  const history = page.getByRole("region", { name: "История восстановления" });
  const rows = history.locator("tbody");
  await history.getByText("Фильтры истории").click();
  await history.getByLabel("Только с перегрузом").check();
  await expect(rows.last()).toContainText("Перегруз");
  const date = await rows.last().locator("time").evaluate(el => new Date(el.dateTime).toLocaleDateString("sv-SE"));
  await history.getByLabel("Местная дата").fill(date);
  await expect(rows).toHaveCount(1);
  await history.getByLabel("Прогресс").selectOption("off-track");
  await expect(history.getByRole("status")).toContainText("Подходящих отметок нет");
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await history.getByText("Фильтры истории").click();
  await button(history, "Сбросить фильтры").click();
  await expect(rows).toHaveCount(5);
});

for (const width of [375, 1280]) {
  test("daily quest visibility is local to a profile at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    const writes = [];
    await page.route("**/api/daily-state?*", route => {
      if (route.request().method() !== "GET") writes.push(route.request().method());
      return route.fulfill({ json: {
        day: "2026-12-24", current: { mood: 4, energy: 3, experience: 10, walk: false, music: true,
          steps: 1000, goal: 7000, screen: null, sleep: null, updatedAt: "2026-12-24T08:00:00Z" },
        progress: { level: 2, today: 10, total: 10, week: 10, thresholds: [0, 0, 20], quests: [] },
        history: [], effects: ["indoors", "music"], recentWalk: false,
      } });
    });
    await openProfile(page, "start");
    const view = page.locator(".daily");
    const rows = view.locator(".quest");
    await expect(rows).toHaveCount(6);
    await button(view, "Настроить квесты").click();
    const checks = view.getByRole("checkbox");
    await expect(checks).toHaveCount(6);
    for (const item of await checks.all()) await item.uncheck();
    await expect(rows).toHaveCount(0);
    await expect(view.getByText("Без прогулки")).toBeVisible();
    await expect(view.getByText("10 / 60 XP")).toBeVisible();
    expect(await view.evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
    expect((await new AxeBuilder({ page }).include(".quest-options").analyze()).violations).toEqual([]);
    await page.reload();
    await expect(button(view, "Показать все квесты")).toBeVisible();
    await openProfile(page, "month");
    await expect(rows).toHaveCount(6);
    await openProfile(page, "start");
    await button(view, "Показать все квесты").click();
    await expect(rows).toHaveCount(6);
    await expect(rows.filter({ hasText: "Музыка" })).toContainText("Отменить");
    await page.evaluate(() => { Storage.prototype.setItem = () => { throw new Error("blocked"); }; });
    await button(view, "Настроить квесты").click();
    await checks.first().uncheck();
    await expect(rows).toHaveCount(5);
    await expect(view.getByText(/Браузер не сохранил/)).toBeVisible();
    expect(writes).toEqual([]);
  });
}

for (const [width, profile] of [[375, "empty"], [1280, "month"]]) {
  test("RPG restores journal and daily answers at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await openProfile(page, profile);
    const view = page.locator(".daily");
    const checkAccessibility = async () => {
      const result = await new AxeBuilder({ page }).include(".daily").analyze();
      expect(result.violations.map(v => v.id)).toEqual([]);
    };
    if (profile === "empty") {
      await page.goto("/#diary");
      await expect(view.locator(".level")).toContainText("Пробуждение");
      await expect(page).toHaveURL(/#today$/);
      await expect(page.locator("nav,.camp,.survey,.personal,.journal-item")).toHaveCount(0);
      await expect(button(page,"＋ Добавить событие")).toHaveCount(0);
      await expect(view.getByRole("progressbar",{name:"Общий опыт"})).toHaveAttribute("aria-valuenow","0");
    }
    await checkAccessibility();
    await button(view, "Хорошо").click();
    await button(view, "Энергия 3 из 5").click();
    if (profile === "empty") await expect(page.locator(".medal")).toHaveText("2");
    await button(view, "10+ ч").click();
    await button(view, "15+ тыс.").click();
    await button(view, "3 ч").click();
    await button(view.getByRole("group", {name:"Гуляли за последние 4 часа?"}), "Нет").click();
    await expect(view.locator(".tile")).toHaveCount(0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await button(view, "Показать бафы и дебафы").click();
    await expect(view.getByText("Лимит экрана")).toBeInViewport();
    await checkAccessibility();
    await expect(view.getByText("Без прогулки")).toBeVisible();
    await button(view.locator(".quest").first(), "Готово").click();
    if (profile === "empty") {
      await expect(page.locator(".medal")).toHaveText("3");
      await expect(view.locator(".xp-track")).toHaveAttribute("aria-valuenow","20");
      await expect(page.locator("nav,.camp")).toHaveCount(0);
    }
    await expect(view.getByText("Лёгкий шаг")).toBeVisible();
    await expect(view.getByText("20 / 60 XP")).toBeVisible();
    const personal = view.locator(".personal");
    await button(personal,"＋ Добавить цель").click();
    await personal.getByLabel("Что сделать?").fill("Собрать альбом");
    if (profile === "empty") {
      await expect(personal.locator("option")).toHaveCount(1);
      await personal.getByLabel("Подарок себе").fill("Книга");
      await button(personal,"Сохранить цель · +10 XP").click();
      await expect(button(personal,"Закрепить")).toHaveCount(0);
      await expect(button(personal,"＋ Своя активность")).toHaveCount(0);
      await expect(button(personal,"Расписание")).toHaveCount(0);
      await button(personal,"✓ Выполнить · +10 XP").click();
      await expect(view.getByText(/Всего 30 XP/)).toBeVisible();
      await page.reload();
      await expect(view.getByText(/Всего 30 XP/)).toBeVisible();
      await expect(button(page,"Дневник")).toHaveCount(0);
      return;
    }
    await personal.getByLabel("Срок").selectOption("3");
    await personal.getByLabel("Подарок себе").fill("Поездка");
    await button(personal,"Сохранить цель · +200 XP").click();
    await button(personal,"✓ Выполнить · +200 XP").click();
    await expect(view.getByText(/Всего 220 XP/)).toBeVisible();
    await button(personal,"Подарки (1)").click();
    await expect(button(personal,"Подарил себе")).not.toHaveCSS("background-color", "rgba(0, 0, 0, 0)");
    await expect(button(personal,"Вернуть в работу")).toHaveCSS("border-top-style", "solid");
    await button(personal,"Подарил себе").click();
    await button(personal,"История целей").click();
    await button(personal,"Вернуть в работу").click();
    await expect(view.getByText(/Всего 20 XP/)).toBeVisible();
    await button(personal,"Закрепить").click();
    await expect(view.locator(".level")).toContainText("Собрать альбом");
    await personal.locator("summary").click();
    await button(personal,"Пн").click();
    await expect(button(personal,"Пн")).toHaveAttribute("aria-pressed","true");
    await checkAccessibility();
    await view.getByText("Лимит экрана").click();
    await expect(page.getByRole("dialog")).toContainText("полуночи");
    await page.keyboard.press("Escape");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    for (const [section, heading] of [["Аналитика","Аналитика"],["Опросы","Опросы"],["План","План восстановления"],["Дневник","Дневник"]]) {
      await button(page, section).click();
      await expect(page.getByRole("heading", {name:heading, exact:true})).toBeVisible();
    }
    await button(page, "＋ Добавить событие").click();
    const dialog = page.getByRole("dialog");
    await dialog.getByLabel("Что произошло").fill("Запись из RPG");
    await dialog.getByLabel("Контекст").fill("Общая история");
    await button(dialog, "Сохранить событие").click();
    await expect(dialog).toBeHidden();
    await page.reload();
    await expect(page.getByText("Запись из RPG", {exact:true})).toBeVisible();
    await button(page, "Сегодня").click();
    await expect(view.getByText("20 / 60 XP")).toBeVisible();
    await button(view, "Изменить данные дня").click();
    await expect(view.getByText("15 000+ шагов")).toBeVisible();
  });
}

for (const [timezoneId, midnight] of [
  ["Europe/Moscow", "2026-12-20T21:00:00Z"],
  ["America/New_York", "2026-11-01T04:00:00Z"],
  ["UTC", "2026-12-21T00:00:00Z"],
]) {
  test.describe("calendar " + timezoneId, () => {
    test.use({ timezoneId });
    test("open tab crosses midnight and graph opens the same local date", async ({ page }) => {
      const boundary = Date.parse(midnight);
      await page.clock.install({ time: new Date(boundary - 15000) });
      const zones = [];
      await page.route("**/api/energy-events", route => route.fulfill({
        json: [boundary - 60000, boundary].map((at, index) => ({
          id: String(index), createdAt: new Date(at).toISOString(), kind: "drainer",
          type: index ? "После полуночи" : "До полуночи", context: "Календарь", impact: 2,
        })),
      }));
      await page.route("**/api/energy-insights?*", async route => {
        const url = new URL(route.request().url());
        zones.push(url.searchParams.get("zone"));
        url.searchParams.set("reference", midnight);
        const response = await route.fetch({ url: url.href });
        const json = await response.json();
        json.days[6].drainerCount = 1;
        json.summary.drainerCount = 1;
        await route.fulfill({ response, json });
      });
      await openProfile(page, "unlocked");
      await expect(page.getByText("До полуночи", { exact: true })).toBeVisible();
      await page.clock.fastForward(31000);
      await expect(page.getByText("После полуночи", { exact: true })).toBeVisible();
      await expect.poll(() => zones).toEqual([timezoneId, timezoneId]);
      await button(page, "Аналитика").click();
      await page.getByRole("group", { name: "Количество записей за день" }).getByRole("button").last().click();
      await button(page, "Записи за этот день →").click();
      await expect(page.locator(".journal-item")).toHaveCount(1);
      await expect(page.locator(".journal-item")).toContainText("После полуночи");
    });
  });
}

test("RPG keeps the survey draft and opens diary actions across sections", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.goto("/?profile=busy");
  await button(page, "Хорошо").click();
  await button(page, "Дневник").click();
  const record = page.locator(".journal-item").first();
  await record.getByRole("button", { name: /Действия с записью/ }).click();
  await record.getByRole("button", { name: /Изменить запись/ }).click();
  await expect(page.getByRole("dialog")).toBeVisible();
  await page.keyboard.press("Escape");
  await page.goBack();
  await expect(button(page, "Хорошо")).toHaveAttribute("aria-pressed", "true");
  await button(page, "План").click();
  await expect(page.getByRole("heading", { name: "План восстановления", level: 1 })).toBeVisible();
  await button(page, "Опросы").click();
  await expect(button(page, "Выгорание · BAT-12")).toBeVisible();
  await button(page, "Аналитика").click();
  await expect(page.getByRole("heading", { name: "Аналитика" })).toBeVisible();
  await button(page, "Дневник").click();
  await expect(button(page, "Дневник")).toBeVisible();
});

test("RPG hides locked routes until progress is available", async ({ page }) => {
  await page.route("**/api/daily-state?*", route => route.fulfill({ status: 503 }));
  await page.goto("/?profile=unlocked#plan");
  await expect(page.locator(".daily [role=alert]")).toBeVisible();
  await expect(button(page, "Создать план")).toHaveCount(0);
  await page.unroute("**/api/daily-state?*");
  await button(page,"Загрузить заново").click();
  await expect(button(page,"Создать план")).toBeVisible();
});

for (const width of [375, 1280]) {
  test("RPG navigation and accessibility at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await page.goto("/?profile=recovery#plan");
    await expect(page.getByRole("heading", { name: "План восстановления", level: 1 })).toBeVisible();
    for (const section of ["План", "Опросы", "Аналитика", "Дневник", "Сегодня"]) {
      const tab = button(page, section);
      await tab.click();
      await expect(tab).toHaveAttribute("aria-current", "page");
      await expect(page.getByText(/Загружаем/)).toHaveCount(0);
      const report = await new AxeBuilder({ page }).withTags(["wcag2a","wcag2aa","wcag21a","wcag21aa"]).analyze();
      expect(report.violations.map(v => v.id), section).toEqual([]);
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    }
  });
}

test("default RPG can open a check-in and reach a plan before completing the survey", async ({ page }) => {
  await page.goto("/?profile=recovery");
  await expect(page.locator(".daily")).toBeVisible();
  await expect(page.getByRole("navigation")).toBeVisible();
  await button(page, "Дневник").click();
  await expect(page).toHaveURL(/#diary$/);
  await page.reload();
  await expect(page.getByRole("heading", { level: 1, name: "Дневник" })).toBeVisible();
  await button(page, "Сегодня").click();
  await button(page, "К шагам плана →").click();
  await button(page, "Отметить состояние").click();
  await expect(page.getByRole("dialog")).toBeVisible();
  await page.keyboard.press("Escape");
});

test("legacy link opens the same RPG without a version switch", async ({ page }) => {
  await page.goto("/?profile=unlocked&ui=v1#diary");
  await expect(page.getByRole("heading", { level: 1, name: "Дневник" })).toBeVisible();
  await button(page, "Сегодня").click();
  await expect(page.locator(".daily")).toBeVisible();
  await expect(page.getByRole("link", { name: /Классика|RPG v2/ })).toHaveCount(0);
});

test("personal activity persists with a schedule after collecting a gift", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await openProfile(page, "start");
  const view = page.locator(".daily");
  await button(view, "Хорошо").click();
  await button(view, "Энергия 4 из 5").click();
  await button(view, "Показать бафы и дебафы").click();
  const panel = page.locator(".personal");
  const add = button(panel,"＋ Добавить цель");
  await add.scrollIntoViewIfNeeded();
  const position = await page.evaluate(()=>scrollY);
  await add.click();
  await expect(panel.getByRole("dialog")).toBeVisible();
  await page.keyboard.press("Escape");
  await expect(add).toBeFocused();
  expect(await page.evaluate(()=>scrollY)).toBe(position);
  await add.click();
  await panel.getByLabel("Что сделать?").fill("Играть на гитаре");
  await panel.getByLabel("Подарок себе").fill("Любимый фильм");
  await expect(button(panel,"Сохранить цель · +10 XP")).toBeEnabled();
  await panel.locator(".schedule summary").click();
  const every = button(panel, "Каждый день");
  await every.click();
  await expect(every).toHaveAttribute("aria-pressed","true");
  await every.click();
  await expect(button(panel,"Пн")).toHaveAttribute("aria-pressed","false");
  await every.click();
  await button(panel, "Вс").click();
  await expect(button(panel, "Вс")).toHaveAttribute("aria-pressed", "false");
  expect(await panel.evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
  expect((await new AxeBuilder({ page }).include(".personal").analyze()).violations.map(x => x.id)).toEqual([]);
  await button(panel,"Сохранить цель · +10 XP").click();
  await expect(add).toBeFocused();
  expect(await page.evaluate(()=>scrollY)).toBe(position);
  await expect(panel.getByText("Играть на гитаре", { exact: true })).toHaveCount(1);
  const tabsTop = () => panel.locator(".tabs").evaluate(el=>el.offsetTop);
  const before = await tabsTop();
  await button(panel, "✓ Выполнить · +10 XP").click();
  await expect(button(panel,"Подарки (1)")).toBeVisible();
  expect(await tabsTop()).toBe(before);
  await expect(button(panel,"Подарил себе")).toHaveCount(0);
  await button(panel,"Подарки (1)").click();
  await button(panel, "Подарил себе").click();
  await expect(button(panel, "Подарил себе")).toBeHidden();
  await page.setViewportSize({ width: 1280, height: 812 });
  await page.reload();
  await button(panel, "Расписание").click();
  await expect(button(panel.locator("article"), "Вс")).toHaveAttribute("aria-pressed", "false");
  await expect(button(panel.locator("article"), "Пн")).toHaveAttribute("aria-pressed", "true");
  await button(panel, "Отключить повтор").click();
  await expect(panel.getByText(/Повторов пока нет/)).toBeVisible();
  await button(panel, "История целей").click();
  await expect(panel.locator(".entry").getByText("Играть на гитаре")).toBeVisible();
  await expect(panel.getByText(/Получено/)).toBeVisible();
});

test("RPG weekly goal survives conflicting tabs and deferred gifts", async ({ page, context }) => {
  await openProfile(page, "busy");
  const view = page.locator(".daily");
  await button(view, "Хорошо").click();
  await button(view, "Энергия 4 из 5").click();
  await button(view.getByRole("group", {name:"Гуляли за последние 4 часа?"}), "Да").click();
  await button(view.getByRole("group", {name:"Сегодня уже разминались?"}), "Да").click();
  await button(view, "Показать бафы и дебафы").click();
  const panel = page.locator(".personal");
  await button(panel,"＋ Добавить цель").click();
  await panel.getByLabel("Что сделать?").fill("Пять страниц");
  await panel.getByLabel("Подарок себе").fill("Вечер кино");
  await panel.getByLabel("Срок").selectOption("1");
  await button(panel,"Сохранить цель · +30 XP").click();
  await expect(panel.getByText("Пять страниц")).toBeVisible();
  const other = await context.newPage();
  await openProfile(other, "busy");
  const finish = "✓ Выполнить · +30 XP";
  await expect(button(other,finish)).toBeVisible();
  await button(panel,finish).click();
  await expect(view.getByText(/Всего 50 XP/)).toBeVisible();
  await button(other,finish).click();
  await expect(other.locator(".daily [role=alert]")).toBeVisible();
  await other.close();
  await button(panel,"Подарки (1)").click();
  await button(panel,"Напомнить позже").click();
  await button(panel,"Отложить").click();
  await expect(panel.locator(".waiting")).toHaveCount(0);
  await page.reload();
  await button(panel,"Подарки (1)").click();
  await expect(panel.getByText("✦ Вечер кино")).toBeVisible();
  await button(panel,"Подарил себе").click();
  await expect(panel.getByText("Нет ожидающих подарков.")).toBeVisible();
});

test("RPG yesterday buffs only show after the survey and explain renewal", async ({ page }) => {
  await page.route("**/api/daily-state?*", async route => {
    const response = await route.fetch();
    const json = await response.json();
    if (json.current) json.effects.push("ownPath", "momentum");
    await route.fulfill({ response, json });
  });
  await openProfile(page,"edge");
  const view=page.locator(".daily");
  await button(view,"Отлично").click();
  await button(view,"Энергия 5 из 5").click();
  await expect(view.locator(".tile")).toHaveCount(0);
  await button(view,"Показать бафы и дебафы").click();
  for (const title of ["Свой путь","В ритме"]) {
    await view.getByText(title,{exact:true}).click();
    await expect(page.getByRole("dialog")).toContainText("завтра");
    await page.keyboard.press("Escape");
  }
  await expect(view.getByText(/Всего 0 XP/)).toBeVisible();
});

test("RPG separates weekly survey, factor map, recovery and BAT unlocks", async ({page})=>{
  let level=6;
  await page.route("**/api/daily-state?*", async route=>{
    const response=await route.fetch();
    const json=await response.json();
    json.progress.level=level;
    json.progress.total=json.progress.thresholds[level-1];
    await route.fulfill({response,json});
  });
  for (level of [6,8,9,10,11,13,14]) {
    await page.goto("/?profile=unlocked&step="+level+"#today");
    await expect(page.locator(".level strong")).toContainText("Уровень "+level+" ·");
    await expect(button(page,"Дневник")).toHaveCount(1);
    await expect(button(page,"Аналитика")).toHaveCount(level>=8?1:0);
    await expect(button(page,"План")).toHaveCount(level>=11?1:0);
    await expect(button(page,"Опросы")).toHaveCount(level>=9?1:0);
    if(level<9)continue;
    await button(page,"Опросы").click();
    const survey=page.locator(".assessment");
    await expect(button(survey,level<10?"Перейти к самочувствию":"Посмотреть факторы")).toBeVisible();
    await expect(button(survey,"Выгорание · BAT-12")).toHaveCount(level>=14?1:0);
    if(level===9){
      for(const question of await survey.locator("fieldset").all())await question.getByRole("radio").first().check();
      await button(survey,"Перейти к самочувствию").click();
      await expect(button(survey,"Сохранить оценку")).toBeVisible();
      await expect(survey.locator(".map")).toHaveCount(0);
      await button(survey,"Очистить ответы").click();
    }
  }
});

test("RPG keeps existing data available and separates plan steps from check-ins", async ({page})=>{
  let level=3;
  await page.route("**/api/daily-state?*", async route=>{
    const response=await route.fetch();
    const json=await response.json();
    json.progress.level=level;
    json.progress.total=json.progress.thresholds[level-1];
    await route.fulfill({response,json});
  });
  await page.goto("/?profile=month#surveys");
  await button(page,"Выгорание · BAT-12").click();
  await expect(page.getByText(/История BAT-12/)).toBeVisible();
  await button(page,"Дневник").click();
  await expect(page.locator(".journal-item").first()).toBeVisible();
  await expect(button(page,"Аналитика")).toHaveCount(0);
  for(level of [3,11,13]){
    await page.goto("/?profile=recovery&step="+level+"#plan");
    await expect(page.locator(".plan .steps")).toBeVisible();
    await expect(button(page,"Отметить состояние")).toHaveCount(level>=13?1:0);
    await expect(page.locator(".plan .adjustment")).toHaveCount(level>=13?1:0);
  }
});

test("locked sections never request data or show their outage", async ({ page }) => {
  let level=1;
  const calls=[];
  await page.route("**/api/**",async route=>{
    const path=new URL(route.request().url()).pathname;
    if(path==="/api/daily-state"){
      const response=await route.fetch();
      const json=await response.json();
      json.progress.level=level;
      json.progress.saved={};
      json.current=null;
      json.history=[];
      return route.fulfill({response,json});
    }
    calls.push(path);
    return route.fulfill({status:503});
  });
  for(level of [1,6,8,11,13]){
    calls.length=0;
    await page.goto("/?profile=unlocked&locked="+level);
    await expect(page.locator(".level strong")).toContainText("Уровень "+level+" ·");
    const expected=["energy-events","energy-insights","recovery-plan","recovery-checkins"]
      .filter((_,i)=>level>=[6,8,11,13][i]).map(x=>"/api/"+x);
    await expect.poll(()=>calls.slice().sort()).toEqual(expected.sort());
    if(level===1)await expect(page.getByRole("alert")).toHaveCount(0);
    else await expect(page.getByRole("alert").first()).toBeVisible();
  }
});
test("templates remain separate from entries and factors open their exact sources", async ({ page }) => {
  await openProfile(page,"month");
  await button(page,"Дневник").click();
  await button(page,"＋ Добавить событие").click();
  const dialog=page.getByRole("dialog");
  await dialog.getByLabel("Что произошло").fill("Новый фактор");
  await dialog.getByLabel("Контекст").fill("Исходный текст");
  await button(dialog,"Сохранить как шаблон").click();
  await expect(dialog.getByText(/Шаблон сохранён/)).toBeVisible();
  await page.keyboard.press("Escape");
  await expect(page.getByText("Новый фактор")).toHaveCount(0);
  await page.reload();
  await button(page,"＋ Добавить событие").click();
  await dialog.getByText("Мои шаблоны").click();
  await button(dialog,"Подставить").click();
  await expect(dialog.getByLabel("Контекст")).toHaveValue("Исходный текст");
  await dialog.getByLabel("Контекст").fill("Вторая версия");
  await button(dialog,"Удалить шаблон").click();
  await button(dialog,"Подтвердить удаление").click();
  await expect(button(dialog,"Подставить")).toHaveCount(0);
  await button(dialog,"Сохранить событие").click();
  await expect(dialog).toBeHidden();
  await button(page,"Аналитика").click();
  const group=page.locator(".insight-panel").first();
  await expect(group.locator(".metric-item").first()).toBeVisible();
  const expand=group.getByRole("button",{name:/Показать все/});
  if(await expand.count()) await expand.click();
  await button(group,"К записям по фактору «Новый фактор»").click();
  await expect(page.locator(".journal-item")).toHaveCount(1);
  await expect(page.locator(".journal-item")).toContainText("Вторая версия");
  await button(page,"Все события").click();
  await expect(page.locator(".journal-item").nth(1)).toBeVisible();
});

async function prepareDay(page,profile) {
  await openProfile(page,profile);
  const view=page.locator(".daily");
  await expect(view.locator(".level")).toBeVisible();
  if(await button(view,"Показать бафы и дебафы").isVisible()){
    await button(view,"Хорошо").click();
    await button(view,"Энергия 4 из 5").click();
    await button(view,"Показать бафы и дебафы").click();
  }
  await expect(view.locator(".personal")).toBeVisible();
}

test("chain, linked recovery step, weekly rest and personal feedback",async({page})=>{
  await page.setViewportSize({width:375,height:812});
  await prepareDay(page,"busy");
  const panel=page.locator(".personal");
  const create=async(title,previous)=>{
    await button(panel,"＋ Добавить цель").click();
    await panel.getByLabel("Что сделать?").fill(title);
    await panel.getByLabel("Подарок себе").fill("Чай");
    if(previous) await panel.getByLabel("После какой цели?").selectOption({label:await panel.getByLabel("После какой цели?").locator("option").filter({hasText:previous}).innerText()});
    else await panel.getByLabel("Шаг плана восстановления").selectOption({index:1});
    await button(panel,"Сохранить цель · +10 XP").click();
    await expect(panel.locator("article").filter({hasText:title}).first()).toBeVisible();
  };
  await create("Первый урок");
  await create("Второй урок","Первый урок");
  const card=title=>panel.locator("article").filter({has:page.locator("b").filter({hasText:title})});
  const finish="✓ Выполнить · +10 XP";
  await expect(button(card("Второй урок"),finish)).toHaveCount(0);
  await button(card("Первый урок"),finish).click();
  await button(card("Второй урок"),finish).click();
  await expect(card("Второй урок")).toHaveCount(0);
  await button(panel,"Расписание").click();
  await expect(panel.locator(".rest h3")).toBeVisible();
  await button(panel.locator(".rest"),"Сб").click();
  await expect(panel.locator(".rest h3")).toContainText("Сб");
  await button(panel,"История целей").click();
  await expect(panel.locator(".activity-history select")).toBeVisible();
  const row=panel.locator(".entry").filter({hasText:"Первый урок"});
  await button(row,"Помогло").click();
  await expect(button(row,"Помогло")).toHaveAttribute("aria-pressed","true");
  await button(page,"План").click();
  await expect(page.locator(".steps input[type=checkbox]").first()).toBeChecked();
  await page.reload();
  await button(page,"Сегодня").click();
  await button(panel,"Расписание").click();
  await expect(panel.locator(".rest h3")).toContainText("Сб");
  await button(panel,"История целей").click();
  await expect(panel.locator(".activity-history select")).toBeVisible();
  await expect(button(row,"Помогло")).toHaveAttribute("aria-pressed","true");
});

test("direction is voluntary, private until save, and transfers only the step",async({page})=>{
  await page.setViewportSize({width:375,height:812});
  await prepareDay(page,"unlocked");
  const section=page.locator(".direction");
  const writes=[];
  page.on("request",r=>{if(r.method()==="POST") writes.push(r.url());});
  const open=button(section,"Что для меня важно?");
  await open.click();
  const moment=section.getByLabel(/Когда мне было/);
  await moment.fill("Личный черновик");
  await button(section,"Закрыть и очистить черновик").click();
  await open.click();
  await expect(moment).toHaveValue("");
  expect(writes).toEqual([]);
  await moment.fill("Было интересно");
  await section.getByLabel(/Какой маленький/).fill("Попробовать урок");
  await section.getByRole("combobox",{name:"Смысл",exact:true}).selectOption("5");
  expect((await new AxeBuilder({page}).include(".direction").analyze()).violations.map(x=>x.id)).toEqual([]);
  expect(await section.evaluate(el=>el.scrollWidth<=el.clientWidth)).toBe(true);
  await button(section,"Сохранить в аккаунте").click();
  await expect(section.getByText(/Размышление сохранено/)).toBeVisible();
  await page.reload();
  await open.click();
  await button(section,"Мои размышления").click();
  await expect(section.getByText(/Важный момент · Было интересно/)).toBeVisible();
  await button(section,"Только шаг в черновик цели").click();
  await expect(page.locator(".personal").getByLabel("Что сделать?")).toHaveValue("Попробовать урок");
  await expect(page.locator(".personal").getByLabel("Подарок себе")).toHaveValue("");
  await page.keyboard.press("Escape");
  expect(writes).toHaveLength(1);
  await button(section,"Удалить размышление").click();
  await button(section,"Подтвердить удаление").click();
  await expect(section.getByText("Сохранённых записей пока нет.")).toBeVisible();
});
test("goal cancellation requires confirmation and counts reflect actual state", async({page})=>{
  await prepareDay(page,"unlocked");
  const panel=page.locator(".personal");
  const title="Урок для друга";
  await button(panel,"＋ Добавить цель").click();
  await panel.getByLabel("Что сделать?").fill(title);
  await panel.getByLabel("Подарок себе").fill("Книга");
  await button(panel,"Сохранить цель · +10 XP").click();
  await expect(button(panel,"Активные (1)")).toBeVisible();
  await expect(button(panel,"Подарки (0)")).toBeVisible();
  const cancel=button(panel,"Отменить цель");
  const dialog=panel.getByRole("dialog");
  const requests=[];
  page.on("request",r=>{if(r.url().includes("/daily-state/quests"))requests.push(r.postDataJSON());});
  await cancel.click();
  await expect(dialog).toContainText(title);
  await expect(button(dialog,"Оставить цель")).toBeFocused();
  await page.keyboard.press("Escape");
  await expect(cancel).toBeFocused();
  await cancel.click();
  await button(dialog,"Оставить цель").click();
  expect(requests).toHaveLength(0);
  await cancel.click();
  await button(dialog,"Подтвердить отмену").click();
  await expect(dialog).toBeHidden();
  await expect(button(panel,"Активные (0)")).toBeVisible();
  expect(requests.map(x=>x.action)).toEqual(["cancel"]);
  await button(panel,"История целей").click();
  await expect(panel.locator(".entry").getByText(title,{exact:true})).toHaveCount(1);
  await expect(panel.locator(".entry")).toContainText("Отменено");
  const totals=await panel.locator(".totals").boundingBox();
  const field=await panel.locator(".activity-history select").boundingBox();
  expect(totals.y-field.y-field.height).toBeGreaterThanOrEqual(12);
});

for(const width of [320,375,946,1280]){
  test("journal spacing and select padding at "+width,async({page})=>{
    await page.setViewportSize({width,height:729});
    await openProfile(page,"month");
    await button(page,"Дневник").click();
    const add=button(page,"＋ Добавить событие");
    const filter=page.getByLabel("Влияние на энергию");
    await expect(filter).toBeVisible();
    expect(await filter.evaluate(el=>parseFloat(getComputedStyle(el).paddingRight))).toBeGreaterThanOrEqual(36);
    expect(await add.evaluate(el=>el.scrollWidth<=el.clientWidth && el.getBoundingClientRect().right<=innerWidth)).toBe(true);
    await add.click();
    const form=page.getByRole("dialog");
    const save=await button(form,"Сохранить событие").boundingBox();
    const template=await button(form,"Сохранить как шаблон").boundingBox();
    expect(Math.max(template.y-save.y-save.height,template.x-save.x-save.width)).toBeGreaterThanOrEqual(10);
    expect(await form.evaluate(el=>el.scrollWidth<=el.clientWidth)).toBe(true);
  });
}

test("week shows local dates, a missing day, and explicit event mood",async({page})=>{
  await openProfile(page,"month");
  const history=page.locator(".state-history");
  await expect(history).toHaveCount(0);
  await button(page,"Дневник").click();
  await button(page,"＋ Добавить событие").click();
  const form=page.getByRole("dialog");
  await form.getByLabel("Что произошло").fill("Трудный звонок");
  await form.getByLabel("Контекст").fill("Утром");
  await form.getByLabel(/Как изменилось настроение/).selectOption("-2");
  await button(form,"Сохранить событие").click();
  await expect(form).toBeHidden();
  await button(page,"Аналитика").click();
  await history.locator("summary").click();
  await expect(history.locator("article")).toHaveCount(7);
  await button(history,"Показать ещё").click();
  await expect(history.locator("article")).toHaveCount(14);
  const chart=page.locator(".trends");
  await expect(chart.locator("svg")).toHaveCount(2);
  await button(chart,"30 дней").click();
  await chart.locator("summary").click();
  await expect(chart.locator("tbody tr")).toHaveCount(30);
  await expect(chart.locator("tbody tr").nth(17).locator("td")).toHaveText(["—","—"]);
  await expect(chart.locator("path").first()).toHaveAttribute("d",/M.+M/);
  await button(chart,"7 дней").click();
  await expect(chart.locator("tbody tr")).toHaveCount(7);
  const mood=page.locator(".highlights .group").filter({hasText:"портит настроение"});
  await mood.getByRole("button",{name:/Трудный звонок/}).click();
  await expect(page.locator(".journal-item")).toHaveCount(1);
  await expect(page.locator(".journal-item")).toContainText("Настроение -2");
});
