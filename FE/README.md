# Digital Queue frontend

React + TypeScript client for Digital Queue. Use Node 24 and start the .NET API on http://localhost:5000. Then run:

    npm ci
    npm run dev

Open http://localhost:3000/. For a fresh clone, copy .env.example to .env before starting Vite. Edit API_TARGET and FRONTEND_URL in .env and restart Vite to change the addresses. Use an HTTP URL for FRONTEND_URL to set the Vite dev server host and port.

Customers can register, book, track and cancel tokens. Staff can call and process tokens at assigned counters. Admins can manage services, operate queues and switch to their own bookings. Sessions are in memory; reloading signs you out.

Run npm run build to type-check and produce dist. For deployment route /api to the backend on the same origin.
