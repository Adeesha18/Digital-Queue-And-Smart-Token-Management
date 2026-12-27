# Digital Queue frontend

React + TypeScript client for Digital Queue.

## Local setup

Use Node.js 24. Follow the [backend setup](../BE/README.md#local-setup-on-windows) in the first terminal and leave the API running at [localhost:5000](http://localhost:5000). In a second PowerShell terminal, start at the repository root:

```powershell
Set-Location FE
if (!(Test-Path .env)) { Copy-Item .env.example .env }
npm.cmd run dev
```

Open [Digital Queue](http://localhost:3000). The backend setup installs frontend dependencies. If you skipped that step or dependencies changed, run `npm.cmd ci` inside this folder before starting Vite.

Edit API_TARGET and FRONTEND_URL in .env and restart Vite to change the addresses. Use an HTTP URL for FRONTEND_URL to set the Vite dev server host and port.

## Using the portal

Customers can register, book, track and cancel tokens. Staff can call and process tokens at assigned counters. Admins can manage services, operate queues and switch to their own bookings. Sessions are in memory; reloading signs you out.

## Build and deployment

Run `npm run build` to type-check and produce dist. For deployment, serve HTTPS and route both /api and /hubs to the backend on the same origin. Set proxy timeouts above the SignalR long-poll timeout. The Vite dev server proxies both through API_TARGET. VITE_API_BASE_URL defaults to /api and VITE_QUEUE_HUB_URL defaults to /hubs/queue on the API origin. Only use public URL values; VITE_ variables are bundled. Development CORS permits http://localhost:3000.

Admin → Organization controls service defaults and exceptional closed dates. Services → New service supports per-day hours and multiple breaks. Counters → Counter hours can narrow those times. A daily limit is a ceiling, not a guarantee of capacity. Live tracking refreshes on queue events, after reconnecting, and every 15 seconds. The expected start is in organization local time; last updated is shown in the viewer’s time zone.

Define REST paths, query builders, the SignalR endpoint and proxy defaults in [apiurl.ts](src/config/apiurl.ts). Keep request handling and shared response types in [api.ts](src/config/api.ts).

Keep shared roles, ticket statuses, validation limits, defaults, refresh intervals, events and messages in [constants.ts](src/config/constants.ts).
