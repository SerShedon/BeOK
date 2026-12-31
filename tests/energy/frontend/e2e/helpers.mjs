import { expect } from "@playwright/test";

export const button = (scope, name) => scope.getByRole("button", { name, exact: true });

export async function openProfile(page, profile) {
  await page.goto("/?profile=" + profile);
  await expect(page.getByRole("heading", { name: "Сегодня", exact: true })).toBeVisible();
  await expect(page.getByText(/Загружаем (план|записи)/)).toHaveCount(0);
  await expect(page.getByRole("alert")).toHaveCount(0);
}

export async function journalFlow(page) {
  const title = "Прогулка после обеда";
  await button(page, "＋ Добавить событие").click();
  const dialog = page.getByRole("dialog");
  await button(dialog, "Даёт силы").click();
  await dialog.getByLabel("Что произошло").fill(title);
  await dialog.getByLabel("Контекст").fill("В парке");
  await dialog.getByLabel("Насколько сильно?").press("End");
  await button(dialog, "Сохранить событие").click();
  await expect(dialog).toBeHidden();
  await button(page, "Аналитика").click();
  const restorers = page.getByRole("article").filter({ has: page.getByRole("heading", { name: "Что даёт силы" }) });
  await expect(restorers.getByText(title, { exact: true })).toBeVisible();
  await page.reload();
  await button(page, "Дневник").click();
  await expect(page.getByText(title, { exact: true })).toBeVisible();
  await button(page, "Действия с записью «" + title + "»").click();
  const remove = button(page, "Удалить запись «" + title + "»");
  const deletes = [];
  page.on("request", request => {
    if (request.method() === "DELETE") deletes.push(request.url());
  });
  await remove.click();
  await expect(dialog).toContainText(title);
  await expect(button(dialog, "Отмена")).toBeFocused();
  await page.keyboard.press("Escape");
  await expect(remove).toBeFocused();
  await remove.click();
  await button(dialog, "Отмена").click();
  await expect(dialog).toBeHidden();
  expect(deletes).toHaveLength(0);
  await remove.click();
  await button(dialog, "Удалить запись").click();
  await expect(dialog).toBeHidden();
  expect(deletes).toHaveLength(1);
  await expect(page.locator(".journal-item")).toHaveCount(0);
  await button(page, "Аналитика").click();
  await expect(page.getByText("За эти семь дней записей пока нет")).toBeVisible();
}
