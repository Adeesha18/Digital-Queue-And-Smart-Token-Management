# Digital Queue frontend

React + TypeScript client for Digital Queue. Use Node 24 and start the .NET API on http://localhost:5000. Then run:

    npm ci
    npm run dev

Open http://localhost:3000/. For a fresh clone, copy .env.example to .env before starting Vite. Edit API_TARGET and FRONTEND_URL in .env and restart Vite to change the addresses. Use an HTTP URL for FRONTEND_URL to set the Vite dev server host and port.

Customers can register, book, track and cancel tokens. Staff can call and process tokens at assigned counters. Admins can manage services, operate queues and switch to their own bookings. Sessions are in memory; reloading signs you out.

Run npm run build to type-check and produce dist. For deployment route both /api and /hubs to the backend on the same origin. Set proxy timeouts above the SignalR long-poll timeout. The Vite dev server proxies both through API_TARGET. VITE_API_BASE_URL defaults to /api and VITE_QUEUE_HUB_URL defaults to /hubs/queue on the API origin. Only use public URL values; VITE_ variables are bundled. Development CORS permits http://localhost:3000.

Admin → Organization controls service defaults and exceptional closed dates. Services → New service supports per-day hours and multiple breaks. Counters → Counter hours can narrow those times. A daily limit is a ceiling, not a guarantee of capacity. Live tracking refreshes on queue events, after reconnecting, and every 15 seconds. The expected start is in organization local time; last updated is shown in the viewer’s time zone.
