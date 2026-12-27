export const roles = {
  customer: "Customer",
  admin: "Admin",
  staff: "Staff",
} as const;
export type Role = (typeof roles)[keyof typeof roles];
export const signInOptions = [roles.customer, "Staff / Admin"] as const;
export const sections = {
  queue: "Queue",
  organization: "Organization",
  services: "Services",
  counters: "Counters",
  staff: "Staff",
} as const;
export type Section = (typeof sections)[keyof typeof sections];

export const ticketStatus = {
  booked: "Booked",
  waiting: "Waiting",
  called: "Called",
  inService: "InService",
  completed: "Completed",
  skipped: "Skipped",
  cancelled: "Cancelled",
} as const;
export const statusOptions = Object.values(ticketStatus);
export const cancellableStatuses: readonly string[] = [
  ticketStatus.booked,
  ticketStatus.waiting,
];

export const weekdays = [
  "Sun",
  "Mon",
  "Tue",
  "Wed",
  "Thu",
  "Fri",
  "Sat",
] as const;
// API day numbers start with Sunday; editors display Monday first.
export const weekdayOrder = [1, 2, 3, 4, 5, 6, 0] as const;
export const clock = {
  minutesPerHour: 60,
  halfDayHours: 12,
  timeLength: 5,
  digits: 2,
} as const;
export const defaults = {
  appName: "Digital Queue",
  durationMinutes: 15,
  dailyTokenLimit: 30,
  firstPage: 1,
} as const;
export const limits = {
  name: 150,
  email: 254,
  passwordMin: 10,
  passwordMax: 128,
  counterName: 100,
  holidayName: 100,
  breakName: 80,
  description: 500,
  dailyTokenLimit: 2147483647,
  durationMinutes: 1440,
  advanceDays: 365,
  tokenDigits: 8,
  pageSize: 50,
  minimumSamples: 5,
  servicePrefix: "[A-Za-z]{1,12}",
} as const;
export const timingMs = {
  dashboardRefresh: 30000,
  trackingRefresh: 15000,
  reconnect: 10000,
  capacityDebounce: 350,
} as const;
export const queueChangedEvent = "QueueChanged";
export const organizationSavedEvent = "organization-saved";
export const connectionState = {
  connecting: "Connecting",
  live: "Live",
  reconnecting: "Reconnecting",
  polling: "Offline · polling",
  offline: "Offline",
} as const;
export const methods = {
  get: "GET",
  post: "POST",
  put: "PUT",
  patch: "PATCH",
} as const;
export const jsonContentType = "application/json";
export const messages = {
  apiUnavailable: "Cannot reach Digital Queue. Check the API server.",
  customerSignIn: "Use customer sign in for this account.",
  missingHoliday: "Enter both a holiday name and date.",
  duplicateHoliday: "A holiday is already configured for that date.",
  settingsSaved: "Organization settings saved.",
  staffCreated: "Staff created. Select counters below to grant access.",
  assignmentsSaved: "Assignments saved.",
  serviceSaved: "Service saved. Manage its providers in Counters.",
  counterCreated: "Counter created. Assign it to a team member in Staff.",
  hoursSaved: "Counter hours saved.",
  deactivated: "Deactivated.",
  reactivated: "Reactivated.",
  cancelReason: "Reason for cancellation",
  skipReason: "Reason for skipping",
  confirmCancellation: (token: string) => `Cancel token #${token}?`,
} as const;
