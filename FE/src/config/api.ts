export type Session = {
  role: "Customer" | "Admin" | "Staff";
  accessToken: string;
};
export type BreakTime = { name: string; start: string; end: string };
export type Hours = {
  day: number;
  opens: string;
  closes: string;
  breaks: BreakTime[];
};
export type Organization = {
  name: string;
  category: string;
  description: string;
  phone: string | null;
  address: string | null;
  email: string | null;
  timeZoneId: string;
  advanceDays: number;
  defaultMinutes: number;
  padding: number;
  prefix: string;
  appointments: boolean;
  opens: string;
  closes: string;
  holidays: string[];
  version: string;
};
export type Settings = { settings: Organization; categories: string[] };
export type Service = {
  serviceId: number;
  name: string;
  dailyTokenLimit: number;
  openDays: number[];
  schedule: Hours[];
  description: string | null;
  prefix: string | null;
  estimatedDurationMinutes: number | null;
  appointments: boolean;
  version: string;
  isActive: boolean;
};
export type Ticket = {
  providerId: number | null;
  providerName: string | null;
  appointmentTime: string | null;
  tokenId: number;
  serviceId: number;
  bookingDate: string;
  tokenNumber: number;
  displayToken: string;
  serviceName: string | null;
  status: string;
  counterId: number | null;
};
export type Counter = {
  slots?: string[];
  offline: boolean;
  opens: string | null;
  closes: string | null;
  breaks: BreakTime[];
  version: string;
  counterId: number;
  name: string;
  serviceId: number;
  currentTokenId: number | null;
  isActive: boolean;
};

export const apiBase = (import.meta.env.VITE_API_BASE_URL || "/api").replace(
  /\/$/,
  "",
);
export const hubUrl =
  import.meta.env.VITE_QUEUE_HUB_URL ||
  new URL("/hubs/queue", new URL(apiBase, location.origin)).href;

export async function request<T>(
  path: string,
  session?: Session,
  body?: object,
  method = body ? "POST" : "GET",
): Promise<T> {
  const response = await fetch(apiBase + "/" + path, {
    method,
    headers: {
      ...(session ? { Authorization: "Bearer " + session.accessToken } : {}),
      ...(body ? { "Content-Type": "application/json" } : {}),
    },
    body: JSON.stringify(body),
  });
  const data = await response.json().catch(() => null);
  if (!response.ok)
    throw new Error(
      Object.values(data?.errors ?? {})
        .flat()
        .join(" ") ||
        data?.title ||
        "Cannot reach Digital Queue. Check the API server.",
    );
  return data;
}
