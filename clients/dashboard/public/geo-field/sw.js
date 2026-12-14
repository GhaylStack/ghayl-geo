// Narrow scope and an exact static allowlist. No API, map tiles or credentials.
const version = "ghayl-geo-field-v5";
const files = ["/geo-field/index.html", "/geo-field/field.js", "/geo-field/vault.js",
  "/geo-field/field.css", "/fonts/tajawal-arabic-400.woff2", "/fonts/tajawal-latin-400.woff2"];
self.addEventListener("install", event => event.waitUntil(
  caches.open(version).then(cache => cache.addAll(files)).then(() => self.skipWaiting())));
self.addEventListener("activate", event => event.waitUntil(
  Promise.all(["ghayl-geo-field-v1", "ghayl-geo-field-v2", "ghayl-geo-field-v3", "ghayl-geo-field-v4"].map(key => caches.delete(key))).then(() => self.clients.claim())));
self.addEventListener("fetch", event => {
  const url = new URL(event.request.url);
  if (event.request.method === "GET" && url.origin === location.origin && files.includes(url.pathname) && !url.search)
    event.respondWith(caches.open(version).then(cache => cache.match(url.pathname)).then(hit => hit || fetch(event.request)));
});
