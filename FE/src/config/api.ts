export type Session = {
  role: "Customer" | "Admin" | "Staff";
  accessToken: string;
};
export type Service = {
  serviceId: number;
  name: string;
  dailyTokenLimit: number;
  openDays: number[];
  isActive: boolean;
};
export type Ticket = {
  providerId: number | null;
  patientName: string | null;
  providerName: string | null;
  appointmentTime: string | null;
  tokenId: number;
  serviceId: number;
  bookingDate: string;
  tokenNumber: number;
  status: string;
  counterId: number | null;
};
export type Counter = {
  slots?: string[];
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
  method = body ? "POST" : "GET",
): Promise<T> {
  const response = await fetch("/api/" + path, {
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
