self.addEventListener('push', (event) => {
  let payload = {
    title: 'AuctionHub Alert',
    body: 'You have a new update on AuctionHub.',
    auctionId: null
  };

  if (event.data) {
    try {
      const parsed = event.data.json();
      payload = Object.assign(payload, parsed);
    } catch (err) {
      payload.body = event.data.text() || payload.body;
    }
  }

  const targetUrl = payload.auctionId
    ? `/pages/auction.html?id=${encodeURIComponent(payload.auctionId)}`
    : '/pages/inbox.html';

  event.waitUntil(
    self.registration.showNotification(payload.title, {
      body: payload.body,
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
