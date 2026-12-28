import {
  type Role,
  clock,
  methods,
  jsonContentType,
  messages,
} from "./constants";
import { apiUrl } from "./apiurl";

export type Session = {
  name: string;
  email: string;
  role: Role;
  accessToken: string;
};
export type BreakTime = { name: string; start: string; end: string };
export type Hours = {
  day: number;
  opens: string;
  closes: string;
  breaks: BreakTime[];
};
export type WorkingDay = {
  day: number;
  isOpen: boolean;
  opens: string;
  closes: string;
};
export type Holiday = { name: string; date: string };
export type Organization = {
  name: string;
  category: string;
  description: string;
  phone: string | null;
  address: string | null;
  email: string | null;
  timeZoneId: string;
  advanceDays: number;
  padding: number;
  prefix: string;
  appointments: boolean;
  opens: string;
  closes: string;
  workingDays: WorkingDay[];
  holidays: Holiday[];
  version: string;
};
export type Settings = {
  settings: Organization;
  timeZones: string[];
};
export type Service = {
  serviceId: number;
  name: string;
  dailyTokenLimit: number;
  openDays: number[];
  schedule: Hours[];
  description: string | null;
  prefix: string | null;
  estimatedDurationMinutes: number;
  inheritOrganizationHours: boolean;
  appointments: boolean;
  version: string;
  isActive: boolean;
};
export type ServicePerformance = {
  serviceId: number;
  name: string;
  isActive: boolean;
  configuredMinutes: number;
  actualAverageMinutes: number | null;
  sampleCount: number;
  activeCounters: number;
  waitingCount: number;
};
export type ProviderCatalog = {
  today: string;
  remaining: number;
  isOpen: boolean;
  holidayName: string | null;
  reason: string | null;
  opens: string | null;
  closes: string | null;
  averageMinutes: number;
  waitingCount: number;
  availableCounters: number;
  estimatedWaitMinutes: number | null;
  nextBreak: BreakTime | null;
  providers: Counter[];
};

export function formatMinutes(totalMinutes: number): string {
  const mins = Math.max(0, Math.round(totalMinutes));
  const hours = Math.floor(mins / clock.minutesPerHour);
  const rest = mins % clock.minutesPerHour;
  if (hours === 0) return rest === 1 ? "1 minute" : `${rest} minutes`;
  const hourLabel = hours === 1 ? "1 hour" : `${hours} hours`;
  if (rest === 0) return hourLabel;
  return `${hourLabel} ${rest === 1 ? "1 minute" : `${rest} minutes`}`;
}

export function formatTime12h(value: string): string {
  const [hStr, mStr] = value.slice(0, clock.timeLength).split(":");
  const h = Number(hStr);
  if (Number.isNaN(h)) return value.slice(0, clock.timeLength);
  const period = h >= clock.halfDayHours ? "PM" : "AM";
  const hour12 = h % clock.halfDayHours || clock.halfDayHours;
  return `${String(hour12).padStart(clock.digits, "0")}:${mStr ?? "00"} ${period}`;
}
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
export type QueueTicket = Ticket & {
  customerName: string;
  customerEmail: string;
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

export async function request<T>(
  path: string,
  session?: Session,
  body?: object,
  method: string = body ? methods.post : methods.get,
): Promise<T> {
  const response = await fetch(apiUrl(path), {
    method,
    headers: {
      ...(session ? { Authorization: "Bearer " + session.accessToken } : {}),
      ...(body ? { "Content-Type": jsonContentType } : {}),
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
        messages.apiUnavailable,
    );
  return data;
}
