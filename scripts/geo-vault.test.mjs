import assert from "node:assert/strict";
import { beforeEach, test } from "node:test";
import { openVault } from "../clients/dashboard/public/geo-field/vault.js";

const slot = "GhaylGeo.dashboard.field.v1";
const session = "GhaylGeo.dashboard.accessToken";
const pass = crypto.randomUUID();
const token = sub => "test." + btoa(JSON.stringify({ tenant: "test", sub })) + ".test";
const initial = () => ({ scope: JSON.stringify(["test", "owner", ""]), expires: Date.now() + 86400000, pending: [] });
beforeEach(() => {
  const store = new Map([[session, token("owner")], ["GhaylGeo.dashboard.tenant", "test"]]);
  Object.defineProperty(globalThis, "localStorage", { configurable: true, value: {
    getItem: key => store.get(key) ?? null,
    setItem: (key, value) => store.set(key, value),
    removeItem: key => store.delete(key),
  } });
});

test("an old tab cannot overwrite a committed finding", async () => {
  const first = await openVault(pass, initial());
  const stale = await openVault(pass);
  await first.save({ ...first.data, pending: ["زيارة"] });
  assert.throws(stale.check, /Session changed/);
  await assert.rejects(stale.save(stale.data), /Session changed/);
  assert.ok(!localStorage.getItem(slot).includes("زيارة"));
  assert.deepEqual((await openVault(pass)).data.pending, ["زيارة"]);
});

test("an unlocked area expires exactly at the deadline and cannot be extended", async t => {
  t.mock.timers.enable({ apis: ["Date"], now: Date.now() });
  const active = await openVault(pass, initial());
  await assert.rejects(active.save({ ...active.data, expires: active.data.expires + 1 }), /Expiry changed/);
  t.mock.timers.tick(86400000);
  assert.throws(active.check, /Expired/);
  await assert.rejects(active.save(active.data), /Expired/);
  await assert.rejects(openVault(pass), /Expired/);
  assert.equal(localStorage.getItem(slot), null);
});

test("sign-out during review prevents replay and storage restoration", async () => {
  const active = await openVault(pass, initial());
  localStorage.removeItem(session);
  localStorage.removeItem(slot);
  assert.throws(active.check, /Session changed/);
  await assert.rejects(active.save(active.data), /Session changed/);
  assert.equal(localStorage.getItem(slot), null);
});

test("quota failure preserves the previous encrypted queue and permits retry", async () => {
  const active = await openVault(pass, initial());
  const original = localStorage.getItem(slot);
  const write = localStorage.setItem;
  localStorage.setItem = () => { throw new DOMException("Full", "QuotaExceededError"); };
  const next = { ...active.data, pending: ["visit"] };
  await assert.rejects(active.save(next), { name: "QuotaExceededError" });
  assert.equal(localStorage.getItem(slot), original);
  localStorage.setItem = write;
  await active.save(next);
  assert.deepEqual((await openVault(pass)).data.pending, ["visit"]);
});

test("same-tenant account changes cannot unlock another inspector's visits", async () => {
  await openVault(pass, initial());
  localStorage.setItem(session, token("other"));
  await assert.rejects(openVault(pass), /Wrong owner/);
  localStorage.setItem("GhaylGeo.dashboard.tenant", "other");
  localStorage.setItem(session, token("owner"));
  await assert.rejects(openVault(pass), /Wrong owner/);
});

test("denial erases only the checked encrypted version", async () => {
  const original = await openVault(pass, initial());
  const stale = await openVault(pass);
  await original.save({ ...original.data, pending: ["visit"] });
  await assert.rejects(stale.erase(), /Session changed/);
  assert.deepEqual((await openVault(pass)).data.pending, ["visit"]);
  await original.erase();
  assert.equal(localStorage.getItem(slot), null);
});
