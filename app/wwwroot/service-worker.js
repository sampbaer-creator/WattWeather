// Development: no caching, so changes show up immediately.
self.addEventListener("install", () => self.skipWaiting());
self.addEventListener("fetch", () => { });
