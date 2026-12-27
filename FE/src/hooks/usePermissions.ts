import { routes } from "../config/apiurl";
import { useEffect, useState } from "react";
import { request, type Session } from "../config/api";

type Access = {
  canRead: boolean;
  canWrite: boolean;
  canUpdate: boolean;
  canDelete: boolean;
};
export type Permissions = Record<
  "services" | "queue" | "bookings" | "counters" | "staff" | "reports",
  Access
> & { assignedOnly: boolean };

export function usePermissions(session: Session) {
  const [result, setResult] = useState<{
    session: Session;
    permissions?: Permissions;
    error?: string;
  }>();
  const [attempt, retry] = useState(0);
  useEffect(() => {
    let active = true;
    request<Permissions>(routes.permissions, session)
      .then((permissions) => {
        if (active) setResult({ session, permissions });
      })
      .catch((error) => {
        if (active) setResult({ session, error: error.message });
      });
    return () => {
      active = false;
    };
  }, [session, attempt]);
  return {
    ...(result?.session === session ? result : {}),
    retry: () => {
      setResult(undefined);
      retry((n) => n + 1);
    },
  };
}
