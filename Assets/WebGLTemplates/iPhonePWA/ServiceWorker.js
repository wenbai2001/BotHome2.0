const CACHE_NAME = {{{ JSON.stringify(COMPANY_NAME + "-" + PRODUCT_NAME + "-" + PRODUCT_VERSION) }}};

self.addEventListener("install", () => {
  self.skipWaiting();
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((k) => k !== CACHE_NAME).map((k) => caches.delete(k))))
      .then(() => self.clients.claim())
  );
});

self.addEventListener("fetch", (event) => {
  if (event.request.method !== "GET") return;
  const url = new URL(event.request.url);
  if (url.origin !== self.location.origin) return;
  if (url.pathname.startsWith("/api/") || url.pathname === "/health") return;

  if (event.request.mode === "navigate" || url.pathname.endsWith(".html") || url.pathname.endsWith("ServiceWorker.js")) {
    event.respondWith(
      fetch(event.request).catch(() => caches.match(event.request))
    );
    return;
  }

  // Hashed Unity /Build/* files are 100% immutable -> Cache-First for instant repeat opens on iPhone!
  if (url.pathname.includes("/Build/")) {
    event.respondWith(
      caches.open(CACHE_NAME).then((cache) =>
        cache.match(event.request).then((cached) => {
          if (cached) return cached;
          return fetch(event.request).then((res) => {
            if (res && res.status === 200) cache.put(event.request, res.clone());
            return res;
          });
        })
      )
    );
    return;
  }

  event.respondWith(
    fetch(event.request)
      .then((res) => {
        if (res && res.status === 200) {
          const clone = res.clone();
          caches.open(CACHE_NAME).then((cache) => cache.put(event.request, clone));
        }
        return res;
      })
      .catch(() => caches.match(event.request))
  );
});

// ===== iOS 16.4+ Standalone PWA Native Web Push (13:14 Daily Reminder & Partner Alerts) =====
self.addEventListener("push", (event) => {
  let data = {
    title: "💕 13:14 BotHome2.0 提醒",
    body: "杭州 ↔ 新加坡心动时刻到啦，点开看看 TA 在干嘛~",
    tag: "bothome-1314",
    url: "./?trigger=1314"
  };

  try {
    if (event.data) {
      const parsed = event.data.json();
      if (parsed && typeof parsed === "object") {
        data = Object.assign(data, parsed);
      }
    }
  } catch (e) {
    try {
      const txt = event.data ? event.data.text() : "";
      if (txt) data.body = txt;
    } catch (_) {}
  }

  // IMPORTANT on iOS: always call showNotification inside event.waitUntil or iOS may revoke push permission!
  event.waitUntil(
    self.registration.showNotification(data.title, {
      body: data.body,
      icon: "icon.png",
      badge: "icon.png",
      tag: data.tag || "dualcity-push",
      renotify: true,
      data: { url: data.url || "./" }
    })
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const targetUrl = new URL((event.notification.data && event.notification.data.url) || "./", self.registration.scope).href;

  event.waitUntil(
    self.clients.matchAll({ type: "window", includeUncontrolled: true }).then((clientsList) => {
      for (const client of clientsList) {
        if (client.url.startsWith(self.registration.scope) && "focus" in client) {
          client.postMessage({ type: "DUALCITY_NOTIFICATION_CLICK", url: targetUrl });
          return client.focus();
        }
      }
      if (self.clients.openWindow) {
        return self.clients.openWindow(targetUrl);
      }
    })
  );
});
