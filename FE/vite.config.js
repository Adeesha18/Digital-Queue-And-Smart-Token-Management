import { apiRoot, hubRoot, developmentTarget } from "./src/config/apiurl.ts";
import { defineConfig, loadEnv } from "vite";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), [
    "API_TARGET",
    "FRONTEND_URL",
    "FRONTEND_PORT",
  ]);
  const target = env.API_TARGET || developmentTarget;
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
        [apiRoot]: target,
        [hubRoot]: target,
      },
    },
  };
});
