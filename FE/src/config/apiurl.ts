// The Vite proxy imports these defaults too. Do not access browser globals at module load.
export const developmentTarget = "http://localhost:5000";
export const apiRoot = "/api";
export const hubRoot = "/hubs";

export function apiUrl(path: string) {
  const base = import.meta.env.VITE_API_BASE_URL || apiRoot;
  return base.replace(/\/$/, "") + "/" + path;
}

export function queueHubUrl() {
  return (
    import.meta.env.VITE_QUEUE_HUB_URL ||
    new URL(hubRoot + "/queue", new URL(apiUrl(""), location.origin)).href
  );
}

export const routes = {
  register: "auth/register",
  login: "auth/login",
  permissions: "permissions/me",
  organization: "organization",
  organizationSettings: "organization/settings",
  services: "services",
  service: (id: number) => `services/${id}`,
  serviceStatus: (id: number) => `services/${id}/status`,
  bookingWindow: "services/booking-window",
  performance: "services/performance",
  capacity: "services/capacity",
  serviceCounters: (id: number) => `services/${id}/counters`,
  providers: (id: number, date: string) =>
    `services/${id}/providers?date=${encodeURIComponent(date)}`,
  queue: (id: number, date: string, page: number) =>
    `services/${id}/queue?date=${encodeURIComponent(date)}&page=${page}`,
  dailyReport: (date: string, id?: number) =>
    `reports/daily?date=${encodeURIComponent(date)}` +
    (id ? `&serviceId=${id}` : ""),
  staff: "staff",
  staffCounters: (id: number) => `staff/${id}/counters`,
  staffStatus: (id: number) => `staff/${id}/status`,
  counters: "counters",
  counterStatus: (id: number) => `counters/${id}/status`,
  counterAvailability: (id: number) => `counters/${id}/availability`,
  callNext: (id: number) => `counters/${id}/call-next`,
  tokens: "tokens",
  myTokens: (page: number) => `tokens/me?page=${page}`,
  position: (id: number) => `tokens/${id}/position`,
  cancel: (id: number) => `tokens/${id}/cancel`,
  start: (id: number) => `tokens/${id}/start`,
  skip: (id: number) => `tokens/${id}/skip`,
  complete: (id: number) => `tokens/${id}/complete`,
} as const;
