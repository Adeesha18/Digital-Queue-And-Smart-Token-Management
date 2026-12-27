import { defineConfig, loadEnv } from "vite";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), [
    "API_TARGET",
    "FRONTEND_URL",
    "FRONTEND_PORT",
  ]);
  const frontendUrl = new URL(env.FRONTEND_URL || "http://localhost:3000/");
  const port = env.FRONTEND_URL
    ? frontendUrl.port || 80
    : env.FRONTEND_PORT || 3000;
  return {
    server: {
      host: frontendUrl.hostname,
      port: Number(port),
      strictPort: true,
      proxy: {
        "/api": env.API_TARGET || "http://localhost:5000",
        "/hubs": env.API_TARGET || "http://localhost:5000",
      },
    },
  };
});
