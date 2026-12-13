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
  if (session !== localStorage.getItem("GhaylGeo.dashboard.accessToken") || previous !== localStorage.getItem(slot))
    throw new Error("Session changed");
  if (Date.now() > data.expires) {
    localStorage.removeItem(slot);
    throw new Error("Expired");
  }
  const save = async next => {
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const body = await crypto.subtle.encrypt({ name: "AES-GCM", iv }, key, encoder.encode(JSON.stringify(next)));
    const value = JSON.stringify({ salt: salt.toBase64(), iv: iv.toBase64(), body: new Uint8Array(body).toBase64() });
    await navigator.locks.request(slot, () => {
      if (Date.now() > next.expires || previous !== localStorage.getItem(slot) ||
        session !== localStorage.getItem("GhaylGeo.dashboard.accessToken")) throw new Error("Session changed");
      localStorage.setItem(slot, value);
      previous = value;
    });
  };
  if (initial) await save(initial);
  return { data, save };
}
