self.addEventListener('install', () => {
  self.skipWaiting();
});

self.addEventListener('activate', (event) => {
  event.waitUntil(self.clients.claim());
});

self.addEventListener('push', (event) => {
  let title = 'AuctionHub';
  let body = 'You have a new auction update.';
  let auctionId = '';

  if (event.data) {
    try {
      const payload = event.data.json();
      if (payload.title) {
        title = payload.title;
      }
      if (payload.body) {
        body = payload.body;
      }
      if (payload.auctionId) {
        auctionId = payload.auctionId;
      }
    } catch (err) {
      const text = event.data.text();
      if (text) {
        body = text;
      }
    }
  }

  const options = {
    body: body,
    data: { auctionId: auctionId }
  };

  event.waitUntil(self.registration.showNotification(title, options));
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  const auctionId = event.notification.data && event.notification.data.auctionId;
  const targetUrl = auctionId
    ? '/pages/auction.html?id=' + auctionId
    : '/pages/inbox.html';

  event.waitUntil(self.clients.openWindow(targetUrl));
});
