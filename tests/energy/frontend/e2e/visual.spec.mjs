import { test, expect } from "@playwright/test";
import { button, openProfile } from "./helpers.mjs";

// Only the screenshot suite uses a fixed API fixture.
const walk = { type: "Прогулка", count: 4, averageImpact: 4.5, averageEffort: 1.5 };
const insights = {
  period: { startAt: "2026-12-18T00:00:00Z", endAt: "2026-12-24T23:59:59.9999999Z" },
  summary: { drainerCount: 3, restorerCount: 4, averageImpact: 4.3 },
  drainers: [{ type: "Встречи подряд", count: 3, averageImpact: 4, averageEffort: 0 }],
  restorers: [walk],
  quickWins: [walk],
  actions: [{
    title: "Запланировать «Прогулка» дважды на следующую неделю",
    detail: "Начните с уже проверенного восстановления, не добавляя новую привычку.",
    effect: "Сильный эффект", difficulty: "Низкая сложность",
  }],
};

for (const width of [375, 1280]) {
  test("week at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await page.route("**/api/**", route => {
      const path = new URL(route.request().url()).pathname;
      if (path === "/api/recovery-plan") return route.fulfill({ status: 204 });
      return route.fulfill({ json: path === "/api/energy-insights" ? insights : [] });
    });
    await openProfile(page, "month");
    await button(page, "Неделя").click();
    await expect(page.getByText(insights.actions[0].title)).toBeVisible();
    await expect(page.getByRole("main")).toHaveScreenshot("week-" + width + ".png");
  });
}
