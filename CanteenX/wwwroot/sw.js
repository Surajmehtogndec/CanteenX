self.addEventListener("install", function (event) {
    self.skipWaiting();
});

self.addEventListener("activate", function (event) {
    event.waitUntil(self.clients.claim());
});

// Background Push Handler (Browser close ya logout hone par bhi chalta hai)
self.addEventListener("push", function (event) {
    let data = {};
    try {
        data = event.data ? event.data.json() : {};
    } catch (e) {
        data = { title: "CanteenX Order Update", body: event.data ? event.data.text() : "" };
    }

    const title = data.title || "CanteenX Order Update";
    const options = {
        body: data.body || "Your order status has been updated.",
        icon: "/favicon.png",
        badge: "/favicon.png",
        tag: data.tag || "canteenx-order",
        renotify: true,
        requireInteraction: true,
        data: {
            url: data.url || "/Orders/MyOrders"
        }
    };

    event.waitUntil(self.registration.showNotification(title, options));
});

// Notification par click karne par order tracking page kholein
self.addEventListener("notificationclick", function (event) {
    event.notification.close();
    const targetUrl = event.notification.data?.url || "/Orders/MyOrders";

    event.waitUntil(
        self.clients.matchAll({ type: "window", includeUncontrolled: true }).then(function (clientList) {
            for (const client of clientList) {
                if (client.url.includes(targetUrl) && "focus" in client) {
                    return client.focus();
                }
            }
            if (self.clients.openWindow) {
                return self.clients.openWindow(targetUrl);
            }
        })
    );
});