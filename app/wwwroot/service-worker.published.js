// Offline support: cache the app shell and framework so WattWeather launches without a network.
self.importScripts("./service-worker-assets.js");
self.addEventListener("install", event => event.waitUntil(onInstall()));
self.addEventListener("activate", event => event.waitUntil(onActivate()));
self.addEventListener("fetch", event => event.respondWith(onFetch(event)));

const cacheNamePrefix = "wattweather-";
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`;
const include = [/\.dll$/, /\.pdb$/, /\.wasm/, /\.js$/, /\.json$/, /\.css$/, /\.woff$/, /\.png$/, /\.jpe?g$/, /\.gif$/, /\.ico$/, /\.svg$/, /\.blat$/, /\.dat$/, /\.webmanifest$/];
// HTML is rewritten after publish (base href), so it is cached without an integrity check.
const exclude = [/^service-worker\.js$/, /\.html$/];
const base = "/";
const baseUrl = new URL(base, self.origin);
const scopeUrl = new URL(self.registration.scope);

async function onInstall() {
    const requests = self.assetsManifest.assets
        .filter(asset => include.some(p => p.test(asset.url)))
        .filter(asset => !exclude.some(p => p.test(asset.url)))
        .map(asset => new Request(new URL(asset.url, scopeUrl), { integrity: asset.hash, cache: "no-cache" }));
    const cache = await caches.open(cacheName);
    await cache.addAll(requests);
    await cache.add(new Request(new URL("index.html", scopeUrl), { cache: "no-cache" }));
    self.skipWaiting();
}

async function onActivate() {
    const keys = await caches.keys();
    await Promise.all(keys.filter(k => k.startsWith(cacheNamePrefix) && k !== cacheName).map(k => caches.delete(k)));
    await self.clients.claim();
}

async function onFetch(event) {
    const request = event.request;
    if (request.method !== "GET" || new URL(request.url).origin !== self.origin) return fetch(request);
    const cache = await caches.open(cacheName);

    if (request.mode === "navigate") {
        // Network first for the page so deploys show up; fall back to the cached shell offline.
        try { return await fetch(request); }
        catch { return (await cache.match(new URL("index.html", scopeUrl))) ?? Response.error(); }
    }
    return (await cache.match(request)) ?? fetch(request);
}
