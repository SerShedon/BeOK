import assert from "node:assert/strict";
import { createRequire } from "node:module";
import { after, test } from "node:test";

const require = createRequire(new URL("../../../src/energy/frontend/package.json", import.meta.url));
const { createServer } = require("vite");
const { createPinia } = require("pinia");
const server = await createServer({
  configFile: false,
  server: { middlewareMode: true, hmr: false, watch: null },
  optimizeDeps: { noDiscovery: true },
  plugins: [{
    name: "test-auth",
    load(id) {
      if (id.endsWith("/auth/keycloak.ts")) {
        return 'export const getAccessToken = async force => force ? "fresh" : "original"';
      }
    },
  }],
});
const originalFetch = globalThis.fetch;
after(async () => {
  globalThis.fetch = originalFetch;
  await server.close();
});

const { formatPeriod } = await server.ssrLoadModule("/lib/format.ts");
const { todayAdjustment, journalEntries } = await server.ssrLoadModule("/lib/day.ts");
const { useEnergyStore } = await server.ssrLoadModule("/stores/energy.ts");
const { useRecoveryStore } = await server.ssrLoadModule("/stores/recovery.ts");

test("confirmed changes survive failed reads and retry only reloads data", async () => {
  const store = useEnergyStore(createPinia());
  const methods = [];
  globalThis.fetch = async (_, { method = "GET" }) => {
    methods.push(method);
    if (method === "POST") return Response.json({ id: "new" }, { status: 201 });
    if (method === "DELETE") return new Response(null, { status: 204 });
    throw Error("offline");
  };
  store.events = [{ id: "old" }];
  await store.addEvent({});
  assert.deepEqual(store.events.map(e => e.id), ["new", "old"]);
  assert.ok(store.error);
  await store.removeEvent("old");
  await store.refreshEnergy();
  assert.deepEqual(store.events.map(e => e.id), ["new"]);
  assert.deepEqual(methods.filter(m => m !== "GET"), ["POST", "DELETE"]);
});

test("analytics outage preserves summary and accepts the new journal", async () => {
  const store = useEnergyStore(createPinia());
  store.insights = { previous: true };
  globalThis.fetch = async path => path.endsWith("events")
    ? Response.json([{ id: "loaded" }]) : new Response(null, { status: 503 });
  await store.refreshEnergy();
  assert.equal(store.events[0].id, "loaded");
  assert.ok(store.insights.previous);
  assert.ok(store.error);
  globalThis.fetch = async () => Response.json([]);
  await store.refreshEnergy();
  assert.equal(store.error, null);
});

test("401 forces token renewal once and rejected write stays rejected", async () => {
  const headers = [];
  globalThis.fetch = async (_, options) => {
    headers.push(options.headers.Authorization);
    return new Response(null, { status: 401 });
  };
  await assert.rejects(useEnergyStore(createPinia()).addEvent({}), /401/);
  assert.deepEqual(headers, ["Bearer original", "Bearer fresh"]);
});

test("replacement clears prior history and check-in applies server plan", async () => {
  const store = useRecoveryStore(createPinia());
  store.checkIns = [{ id: "previous" }];
  globalThis.fetch = async () => Response.json({ id: "plan" });
  await store.savePlan({});
  assert.equal(store.checkIns.length, 0);
  globalThis.fetch = async () => Response.json({ plan: { id: "plan", loadScore: 3 }, checkIn: { id: "new" } });
  await store.submitCheckIn({ planId: "plan" });
  assert.equal(store.plan.loadScore, 3);
  assert.equal(store.checkIns[0].id, "new");
});

test("a delayed initial read cannot replace a new plan with old history", async () => {
  const store = useRecoveryStore(createPinia());
  const pending = Promise.withResolvers();
  globalThis.fetch = async (path, options) => {
    if (options.method === "POST") return Response.json({ id: "current" });
    await pending.promise;
    return Response.json(path.endsWith("checkins") ? [{ id: "old" }] : { id: "previous" });
  };
  const initial = store.refreshRecovery();
  await store.savePlan({});
  pending.resolve();
  await initial;
  assert.equal(store.plan.id, "current");
  assert.equal(store.checkIns.length, 0);
});

test("Today separates local dates without reordering the stored journal", () => {
  const today = new Date(2026, 11, 24, 12);
  const before = { createdAt: new Date(2026, 11, 23, 23, 59).toISOString() };
  const start = { createdAt: new Date(2026, 11, 24).toISOString() };
  const noon = { createdAt: today.toISOString() };
  const events = [before, start, noon];
  assert.deepEqual(journalEntries(events, today), [noon, start]);
  assert.deepEqual(journalEntries(events), [noon, start, before]);
  assert.deepEqual(events, [before, start, noon]);
});

test("only a check-in from today changes the daily prompt", () => {
  const now = new Date(2026, 11, 24, 12);
  const adjustment = { checkInAt: now.toISOString(), energy: 3, stress: 4 };
  assert.equal(todayAdjustment(null, now), null);
  assert.equal(todayAdjustment(adjustment, now), adjustment);
  assert.equal(todayAdjustment(adjustment, new Date(2026, 11, 25)), null);
});

test("weekly dates display device calendar boundaries across year changes", () => {
  const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  const period = formatPeriod(new Date(2026, 11, 18), new Date(2026, 11, 24, 23, 59));
  assert.match(period, /^18–24 .*2026/);
  assert.ok(period.endsWith(" · " + zone));
  const newYear = formatPeriod(new Date(2026, 11, 29), new Date(2027, 0, 4, 23, 59));
  assert.match(newYear, /^29 .*2026.* – 4 .*2027/);
});

test("a rejected walk change cannot renew a walk through the next energy update", async () => {
  const { useDailyStore } = await server.ssrLoadModule("/stores/daily.ts");
  const store = useDailyStore(createPinia());
  const current = { walk: true, revision: 1, energy: 2, goal: 7000 };
  const day = { current, day: "2026-12-29", recentWalk: true };
  const posts = [];
  globalThis.fetch = async (_, { body }) => {
    if (!body) return Response.json(day);
    posts.push(JSON.parse(body));
    return posts.length === 1 ? new Response(null, { status: 503 }) :
      Response.json({ ...day, current: { ...current, energy: 3 } });
  };
  await store.load();
  await store.toggle("walk");
  assert.ok(store.error);
  assert.equal(store.current.walk, true);
  await store.rate("energy", 3);
  assert.equal(store.current.energy, 3);
  assert.deepEqual(posts.map(p => [p.walk, p.renewWalk]), [[false, true], [true, false]]);
});

test("a stale personal quest cannot change XP and reload uses the new revision", async () => {
  const { useDailyStore } = await server.ssrLoadModule("/stores/daily.ts");
  const store = useDailyStore(createPinia());
  const day = { day:"2026-12-30", current:{revision:1}, progress:{revision:7,total:20} };
  const revisions = [];
  globalThis.fetch = async (url,{body})=>{
    if(!body) return Response.json(day);
    assert.match(url,/daily-state\/quests/);
    revisions.push(JSON.parse(body).revision);
    return revisions.length===1 ? new Response(null,{status:409}) :
      Response.json({...day,progress:{revision:9,total:50}});
  };
  await store.load();
  await store.change({action:"complete",id:"test"});
  assert.ok(store.error);
  assert.equal(store.data.progress.total,20);
  day.progress.revision++;
  await store.load();
  await store.change({action:"complete",id:"test"});
  assert.deepEqual(revisions,[7,8]);
  assert.equal(store.data.progress.total,50);
});
