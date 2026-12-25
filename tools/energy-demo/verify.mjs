// Run against a freshly started demo. Never accept an external API URL.
import assert from "node:assert/strict";

const root = "http://127.0.0.1:5199/api/";
async function request(profile, path, method = "GET", payload) {
  const response = await fetch(root + path, {
    redirect: "error",
    method,
    headers: { "X-Test-User": profile, "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });
  assert.ok(response.ok, profile + " " + path + ": " + response.status);
  return response.status === 204 ? null : response.json();
}

assert.equal((await fetch(root + "energy-events", { redirect: "error" })).status, 400);
const counts = { empty: 0, start: 9, month: 90, busy: 42, recovery: 42, edge: 264 };
for (const [profile, count] of Object.entries(counts)) {
  const events = await request(profile, "energy-events");
  assert.equal(events.length, count, profile);
  const { summary, period, days } = await request(profile, "energy-insights");
  assert.equal(days.length, 7);
  assert.equal(days.reduce((sum, day) => sum + day.drainerCount, 0), summary.drainerCount);
  assert.equal(days.reduce((sum, day) => sum + day.restorerCount, 0), summary.restorerCount);
  const inWindow = events.filter(e => Date.parse(e.createdAt) >= Date.parse(period.startAt)
    && Date.parse(e.createdAt) <= Date.parse(period.endAt));
  assert.equal(inWindow.length, summary.drainerCount + summary.restorerCount);
  if (profile === "busy") assert.ok(summary.drainerCount > summary.restorerCount);
  if (profile === "recovery") assert.ok(summary.restorerCount > summary.drainerCount);
  if (profile === "edge") assert.ok(events.some(e => e.type.length === 500));
  const plan = await request(profile, "recovery-plan");
  const history = await request(profile, "recovery-checkins");
  assert.equal(Boolean(plan), count > 9);
  assert.equal(history.length, !plan ? 0 : profile === "month" ? 13 : 14);
  if (profile === "busy") assert.ok(plan.loadScore < plan.dailyAdjustment.baselineLoad);
  console.log(profile, count, "events,", history.length, "check-ins");
}

const created = await request("empty", "energy-events", "POST", {
  kind: "restorer", type: "Проверка", context: "Демо", impact: 4, effort: 1,
});
try {
  assert.equal((await request("empty", "energy-events"))[0].id, created.id);
  assert.equal((await request("start", "energy-events")).length, counts.start);
  assert.equal((await request("empty", "energy-insights")).summary.restorerCount, 1);
} finally {
  await request("empty", "energy-events/" + encodeURIComponent(created.id), "DELETE");
}
assert.deepEqual(await request("empty", "energy-events"), []);
console.log("Write, isolation, analytics and cleanup OK");
