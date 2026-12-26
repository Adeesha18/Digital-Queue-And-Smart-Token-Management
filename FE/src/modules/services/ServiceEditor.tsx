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
          ? "services/" + target.serviceId + (status ? "/status" : "")
          : "services",
        session,
        body,
        status ? "PATCH" : target ? "PUT" : "POST",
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
        <form
          className="service-editor"
          onSubmit={(e) => {
            e.preventDefault();
            const data = new FormData(e.currentTarget);
            const openDays = data.getAll("days").map(Number);
            if (!openDays.length) {
              setError("Select at least one open day.");
              return;
            }
            save({
              name: data.get("name"),
              dailyTokenLimit: Number(data.get("limit")),
              openDays,
            });
          }}
        >
          <label>
            Service name
            <input
              required
              maxLength={150}
              name="name"
              defaultValue={current?.name}
            />
          </label>
          <label>
            Daily token limit
            <input
              required
              type="number"
              min={1}
              max={2147483647}
              name="limit"
              defaultValue={current?.dailyTokenLimit}
            />
          </label>
          <fieldset>
            <legend>Open days</legend>
            <article>
              {["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"].map(
                (day, index) => (
                  <label key={day}>
                    <input
                      type="checkbox"
                      name="days"
                      value={index}
                      defaultChecked={current?.openDays.includes(index)}
                    />
                    {day}
                  </label>
                ),
              )}
            </article>
          </fieldset>
          <article>
            <button>Save service</button>
            <button
              type="button"
              className="link"
              onClick={() => {
                setEditing(undefined);
                setError("");
              }}
            >
              Cancel
            </button>
          </article>
        </form>
      )}
      {error && <p role="alert">{error}</p>}
    </fieldset>
  );
}
