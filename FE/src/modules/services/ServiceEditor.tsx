import { methods } from "../../config/constants";
import { routes } from "../../config/apiurl";
import ServiceForm from "./ServiceForm";
import { useState } from "react";
import { request, type Session, type Service } from "../../config/api";
import type { Permissions } from "../../hooks/usePermissions";

type Props = {
  session: Session;
  service?: Service;
  access: Permissions["services"];
  saved: (id: number) => void;
};

export default function ServiceEditor({
  session,
  service,
  access,
  saved,
}: Props) {
  const [editing, setEditing] = useState<"create" | "update">();
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const current = editing === "update" ? service : undefined;
  async function save(body: object, status = false) {
    setSaving(true);
    setError("");
    const target = status ? service : current;
    try {
      const result = await request<Service>(
        target
          ? status
            ? routes.serviceStatus(target.serviceId)
            : routes.service(target.serviceId)
          : routes.services,
        session,
        body,
        status ? methods.patch : target ? methods.put : methods.post,
      );
      setEditing(undefined);
      saved(result.serviceId);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setSaving(false);
    }
  }
  return (
    <fieldset disabled={saving}>
      {!editing ? (
        <article>
          {access.canWrite && (
            <button onClick={() => setEditing("create")}>New service</button>
          )}
          {service && access.canUpdate && (
            <button onClick={() => setEditing("update")}>Edit service</button>
          )}
          {service &&
            (service.isActive ? access.canDelete : access.canUpdate) && (
              <button
                className="link"
                onClick={() => save({ isActive: !service.isActive }, true)}
              >
                {service.isActive ? "Disable" : "Reactivate"}
              </button>
            )}
        </article>
      ) : (
        <ServiceForm
          service={current}
          session={session}
          save={save}
          cancel={() => {
            setEditing(undefined);
            setError("");
          }}
        />
      )}
      {error && <p role="alert">{error}</p>}
    </fieldset>
  );
}
