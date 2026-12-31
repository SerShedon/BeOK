import { test, expect } from "@playwright/test";
import { button, openProfile } from "./helpers.mjs";

// Only the screenshot suite uses a fixed API fixture.
const walk = { eventIds:["w1","w2","w3","w4"], type: "Прогулка", count: 4, averageImpact: 4.5, averageEffort: 1.5 };
const insights = {
  period: { startAt: "2026-12-18T00:00:00Z", endAt: "2026-12-24T23:59:59.9999999Z" },
  days: [[1, 0], [0, 1], [0, 0], [1, 2], [0, 0], [1, 0], [0, 1]]
    .map(([drainerCount, restorerCount], i) => ({ date: "2026-12-" + (18 + i), drainerCount, restorerCount })),
  summary: { drainerCount: 3, restorerCount: 4, averageImpact: 4.3 },
  leaders: {
    strongestLoss:[{type:"Встречи подряд",average:4,count:3,eventIds:["d1","d2","d3"]}],
    mostFrequentLoss:[{type:"Встречи подряд",average:4,count:3,eventIds:["d1","d2","d3"]}],
    strongestGain:[{type:"Прогулка",average:4.5,count:4,eventIds:walk.eventIds}],
    moodLoss:[], moodGain:[{type:"Прогулка",average:1.5,count:2,eventIds:["w1","w2"]}]
  },
  comparison: {
    previousPeriod: { startAt: "2026-12-11T00:00:00Z", endAt: "2026-12-17T23:59:59Z" },
    previousDrainerCount: 2, previousRestorerCount: 5, drainerChange: 1, restorerChange: -1,
  },
  drainers: [{ eventIds:["d1","d2","d3"], type: "Встречи подряд", count: 3, averageImpact: 4, averageEffort: 0 }],
  restorers: [walk],
  quickWins: [walk],
  actions: [{
    actionKey: "walk", rating: null,
    title: "«Прогулка» дважды за неделю",
    detail: "Вы отметили это 4 раза. Попробуйте заранее выбрать два удобных дня.",
    effect: "Высокий эффект", difficulty: "Низкая сложность",
  }, {
    actionKey: "meetings", rating: null,
    title: "Снизить нагрузку от «Встречи подряд»",
    detail: "Вы отметили потерю сил 3 раза. Попробуйте оставить время на паузу.",
    effect: "Высокий эффект", difficulty: "Низкая сложность",
  }],
};

for (const width of [375, 1280]) {
  test("week at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await page.route("**/api/**", route => {
      const path = new URL(route.request().url()).pathname;
      if (path === "/api/recovery-plan") return route.fulfill({ status: 204 });
      if (path === "/api/daily-state") return route.fulfill({ json: { day:"2026-12-24",current: {mood:4,energy:3,steps:null,goal:7000,sleep:null,screen:null,experience:0}, history: insights.days.slice(0,-1).map(({date},i)=>({day:date,mood:[2,3,4,null,5,3][i],energy:[4,3,3,5,2,4][i],steps:null,screen:null,sleep:null})), effects: [], progress:{level:15,rewards:[10,30,80,200],total:2500,today:0,week:0,quests:[],thresholds:[0,0,20,60,120,200,300,450,600,800,1000,1300,1600,2000,2500]} } });
      return route.fulfill({ json: path === "/api/energy-insights" ? insights : [] });
    });
    await openProfile(page, "month");
    await button(page, "Аналитика").click();
    await expect(page.getByText(insights.actions[0].title)).toBeVisible();
    await page.addStyleTag({ content: ".rail nav { visibility: hidden }" });
    await expect(page.getByRole("main")).toHaveScreenshot("week-" + width + ".png");
    const day = button(page, "пн, 21 декабря · забрали силы 1 · дали силы 2");
    await day.press("Enter");
    await expect(day).toHaveAttribute("aria-pressed", "true");
    await expect(page.getByText("21 декабря · забрали силы 1 · дали силы 2")).toBeVisible();
    await button(page, "вт, 22 декабря · нет записей").click();
    await expect(page.getByText("22 декабря · нет записей")).toBeVisible();
    await page.getByText("Другие идеи на неделю", { exact: false }).click();
    await expect(page.getByText(insights.actions[1].title)).toBeVisible();
  });
}

for (const width of [375, 1280]) {
  test("RPG survey and effects at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    let daily, saved;
    await page.route("**/api/**", route => {
      const req = route.request();
      const path = new URL(req.url()).pathname;
      if (path === "/api/recovery-plan") return route.fulfill({ status: 204 });
      if (path === "/api/daily-state/quests") {
        saved = req.postDataJSON();
        daily.progress.quests = [{...saved,id:"goal",reward:10}];
        return route.fulfill({json:daily});
      }
      if (path !== "/api/daily-state") return route.fulfill({ json: path === "/api/energy-insights" ? insights : [] });
      const current = req.method() === "POST" ? { ...req.postDataJSON(), revision: 1, experience: 10 } : null;
      daily = { day: "2026-12-24", current, recentWalk: null, yesterday: false,
        progress: { level: 15, periodLevels:[3,7,12,15], rewards:[10,30,80,200], week:current ? 10 : 0, total: current ? 2510 : 2500, today: current ? 10 : 0, thresholds:[0,0,20,60,120,200,300,450,600,800,1000,1300,1600,2000,2500], quests:[] },
        effects: current ? ["steps", "screen"] : [], history: [] };
      return route.fulfill({json:daily});
    });
    await page.goto("/");
    const view = page.locator(".daily");
    await button(view, "Хорошо").click();
    await button(view, "Энергия 3 из 5").click();
    await button(view, "15+ тыс.").click();
    await button(view, "3 ч").click();
    await expect(page.getByRole("navigation")).toHaveScreenshot("navigation-" + width + ".png");
    // The fixed mobile bar is captured separately so it cannot cover the tall survey.
    await page.addStyleTag({ content: ".rail nav { visibility: hidden }" });
    await expect(view).toHaveScreenshot("survey-" + width + ".png");
    await button(view, "Показать бафы и дебафы").click();
    await expect(view.getByText("Лимит экрана")).toBeVisible();
    await expect(view).toHaveScreenshot("effects-" + width + ".png");
    await button(view, "Настроить квесты").click();
    await view.getByRole("checkbox", { name: "Тренировка" }).uncheck();
    await expect(view.locator(".quest-options")).toHaveScreenshot("quest-options-" + width + ".png");
    const add = button(view, "＋ Добавить цель");
    await add.evaluate(el=>el.scrollIntoView({block:"center"}));
    const top = await page.evaluate(()=>scrollY);
    await add.click();
    await page.keyboard.press("Escape");
    await expect(add).toBeFocused();
    expect(await page.evaluate(()=>scrollY)).toBe(top);
    await add.click();
    await view.locator(".schedule summary").click();
    await view.getByLabel("Что сделать?").fill("Играть на гитаре");
    await button(view, "Вт").click();
    await button(view, "Чт").click();
    await view.getByLabel("Подарок себе").fill("Любимый фильм");
    await expect(view.getByRole("dialog")).toHaveScreenshot("activity-" + width + ".png");
    await button(view, "Сохранить цель · +10 XP").click();
    await expect(add).toBeFocused();
    expect(await page.evaluate(()=>scrollY)).toBe(top);
    expect(saved).toMatchObject({action:"activity",repeatMask:20});
    await add.click();
    await view.getByLabel("Что сделать?").fill("Прогулка");
    await view.getByLabel("Подарок себе").fill("Чай");
    await button(view, "Сохранить цель · +10 XP").click();
    await expect(add).toBeFocused();
    expect(saved.action).toBe("create");
  });
}
