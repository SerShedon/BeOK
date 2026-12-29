import { expect } from "@playwright/test";

export const button = (scope, name) => scope.getByRole("button", { name, exact: true });

export async function openProfile(page, profile) {
  await page.goto("/?ui=v1&profile=" + profile);
  await expect(page.getByRole("heading", { name: "Сегодня", exact: true })).toBeVisible();
  await expect(page.getByText(/Загружаем (план|записи)/)).toHaveCount(0);
  await expect(page.getByRole("alert")).toHaveCount(0);
}

export async function journalFlow(page, rpg = false) {
  const title = "Прогулка после обеда";
  await button(page, "＋ Добавить событие").click();
  const dialog = page.getByRole("dialog");
  await button(dialog, "Даёт силы").click();
  await dialog.getByLabel("Что произошло").fill(title);
  await dialog.getByLabel("Контекст").fill("В парке");
  await dialog.getByLabel("Насколько сильно?").press("End");
  await button(dialog, "Сохранить событие").click();
  await expect(dialog).toBeHidden();
  await button(page, "Неделя").click();
  const restorers = page.getByRole("article").filter({ has: page.getByRole("heading", { name: "Что даёт силы" }) });
  await expect(restorers.getByText(title, { exact: true })).toBeVisible();
  await page.reload();
  await button(page, rpg ? "Дневник" : "Журнал").click();
  await expect(page.getByText(title, { exact: true })).toBeVisible();
  if (rpg) await button(page, "Действия с записью «" + title + "»").click();
  await button(page, "Удалить запись «" + title + "»").click();
  await expect(page.getByRole("article")).toHaveCount(0);
  await button(page, "Неделя").click();
  await expect(page.getByText("За эти семь дней записей пока нет")).toBeVisible();
}
