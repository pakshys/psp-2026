self.addEventListener('push', (event) => {
  let payload = { title: 'AuctionHub', url: '/pages/inbox.html', notificationId: undefined };

  if (event.data) {
    try {
      payload = Object.assign(payload, event.data.json());
    } catch (err) {
      // ignore malformed payloads, show the generic notification
    }
  }

  // Only allow app-relative URLs (never open another site from a push)
  const targetUrl = typeof payload.url === 'string' && payload.url.startsWith('/') && !payload.url.startsWith('//')
    ? payload.url
    : '/pages/inbox.html';

  event.waitUntil(
    self.registration.showNotification(payload.title, {
      body: 'Open AuctionHub to see the details.',
      tag: payload.notificationId,   // §8.2: same notification delivered twice → shown once
      data: { url: targetUrl }
    })
  );
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  const targetUrl = event.notification?.data?.url || '/pages/inbox.html';

  event.waitUntil(
    self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then((clientList) => {
      for (const client of clientList) {
        if ('focus' in client) {
          client.focus();
          if ('navigate' in client) {
            return client.navigate(targetUrl);
          }
          return client;
        }
      }
      if (self.clients.openWindow) {
        return self.clients.openWindow(targetUrl);
      }
      return null;
    })
  );
});
