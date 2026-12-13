// Only ciphertext persists. The passphrase never leaves this browser.
const slot = "GhaylGeo.dashboard.field.v1";
const encoder = new TextEncoder();
const bytes = text => Uint8Array.fromBase64(text);
async function derive(passphrase, salt) {
  const key = await crypto.subtle.importKey("raw", encoder.encode(passphrase), "PBKDF2", false, ["deriveKey"]);
  return crypto.subtle.deriveKey({ name: "PBKDF2", salt, iterations: 600000, hash: "SHA-256" },
    key, { name: "AES-GCM", length: 256 }, false, ["encrypt", "decrypt"]);
}
export async function openVault(passphrase, initial) {
  let previous = localStorage.getItem(slot);
  if (Boolean(previous) === Boolean(initial) || passphrase.length < 12) throw new Error("Unavailable");
  const session = localStorage.getItem("GhaylGeo.dashboard.accessToken");
  if (!session) throw new Error("Signed out");
  const packet = previous && JSON.parse(previous);
  const salt = packet ? bytes(packet.salt) : crypto.getRandomValues(new Uint8Array(16));
  const key = await derive(passphrase, salt);
  const data = initial ?? JSON.parse(new TextDecoder().decode(await crypto.subtle.decrypt(
    { name: "AES-GCM", iv: bytes(packet.iv) }, key, bytes(packet.body))));
  const expires = data.expires;
  const tenant = localStorage.getItem("GhaylGeo.dashboard.tenant");
  const payload = session.split(".")[1];
  const claims = JSON.parse(new TextDecoder().decode(Uint8Array.fromBase64(
    payload.replace(/-/g, "+").replace(/_/g, "/"))));
  const [ownerTenant, owner] = JSON.parse(data.scope);
  if (!owner || !tenant || tenant !== ownerTenant || claims.tenant !== tenant || claims.sub !== owner || claims.act_sub)
    throw new Error("Wrong owner");
  const check = () => {
    if (tenant !== localStorage.getItem("GhaylGeo.dashboard.tenant") || session !== localStorage.getItem("GhaylGeo.dashboard.accessToken") || previous !== localStorage.getItem(slot))
      throw new Error("Session changed");
    if (!Number.isFinite(expires) || Date.now() >= expires) throw new Error("Expired");
  };
  await navigator.locks.request(slot, async () => {
    try { check(); }
    catch (error) {
      if (session === localStorage.getItem("GhaylGeo.dashboard.accessToken") && previous && previous === localStorage.getItem(slot) && Date.now() >= expires)
        localStorage.removeItem(slot);
      throw error;
    }
  });
  const save = async next => {
    check();
    if (next.expires !== expires) throw new Error("Expiry changed");
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const body = await crypto.subtle.encrypt({ name: "AES-GCM", iv }, key, encoder.encode(JSON.stringify(next)));
    const value = JSON.stringify({ salt: salt.toBase64(), iv: iv.toBase64(), body: new Uint8Array(body).toBase64() });
    await navigator.locks.request(slot, async () => {
      check();
      localStorage.setItem(slot, value);
      previous = value;
    });
  };
  if (initial) await save(initial);
  const erase = () => navigator.locks.request(slot, async () => {
    check();
    localStorage.removeItem(slot);
  });
  return { data, save, check, erase };
}
