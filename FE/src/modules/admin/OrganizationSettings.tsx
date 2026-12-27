import { useState, useEffect, type FormEvent } from "react";
import {
  request,
  type Settings,
  type Organization,
  type Session,
} from "../../config/api";

export function useSettings(session: Session) {
  const [data, setData] = useState<Settings>();
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true;
    request<Settings>("organization/settings", session)
      .then((result) => {
        if (active) setData(result);
      })
      .catch((e) => {
        if (active) setError(e.message);
      });
    return () => {
      active = false;
    };
  }, [session]);
  return { data, error, setData };
}

export default function OrganizationSettings({
  session,
}: {
  session: Session;
}) {
  const { data, error, setData } = useSettings(session);
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);
  const [date, setDate] = useState("");
  if (!data) return <p role="status">{error || "Loading settings…"}</p>;
  const org = data.settings;
  function edit(changes: Partial<Organization>) {
    setData(
      (current) =>
        current && {
          ...current,
          settings: { ...current.settings, ...changes },
        },
    );
    setMessage("");
  }
  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    try {
      const result = await request<Organization>(
        "organization/settings",
        session,
        { ...org, email: org.email || null, phone: org.phone || null },
        "PUT",
      );
      edit(result);
      window.dispatchEvent(new Event("organization-saved"));
      setMessage("Organization settings saved.");
    } catch (e) {
      setMessage((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  function field(
    key: keyof Organization,
    label: string,
    type = "text",
    required = false,
    min = 1,
    max = 1440,
  ) {
    return (
      <label>
        {label}
        <input
          type={type}
          required={required}
          min={type === "number" ? min : undefined}
          max={type === "number" ? max : undefined}
          value={String(org[key] ?? "")}
          onChange={(e) =>
            edit({
              [key]:
                type === "number" ? Number(e.target.value) : e.target.value,
            })
          }
        />
      </label>
    );
  }
  return (
    <form className="management configuration" onSubmit={save}>
      <fieldset disabled={busy}>
        <h2>Organization settings</h2>
        <div className="form-grid">
          {field("name", "Organization name", "text", true)}
          <label>
            Organization type
            <select
              required
              value={org.category}
              onChange={(e) => edit({ category: e.target.value })}
            >
              {!data.categories.includes(org.category) && (
                <option value={org.category} disabled>
                  {org.category} — choose type
                </option>
              )}
              {data.categories.map((c) => (
                <option key={c}>{c}</option>
              ))}
            </select>
          </label>
          {field("description", "Description")}
          {field("address", "Address")}
          {field("phone", "Phone", "tel")}
          {field("email", "Email", "email")}
          {field("timeZoneId", "Time zone", "text", true)}
          {field(
            "advanceDays",
            "Advance booking (days)",
            "number",
            true,
            0,
            365,
          )}
          {field("prefix", "Organization prefix (optional)")}
          {field("padding", "Token digits", "number", true, 1, 8)}
        </div>
        <h3>Service defaults</h3>
        <div className="form-grid">
          {field("opens", "Opening time", "time", true)}
          {field("closes", "Closing time", "time", true)}
          {field(
            "defaultMinutes",
            "Average duration (minutes)",
            "number",
            true,
          )}
        </div>
        <label>
          <input
            type="checkbox"
            checked={org.appointments}
            onChange={(e) => edit({ appointments: e.target.checked })}
          />{" "}
          Allow timed appointments
        </label>
        <h3>Holidays and closures</h3>
        <article>
          <input
            aria-label="Closure date"
            type="date"
            value={date}
            onChange={(e) => setDate(e.target.value)}
          />
          <button
            type="button"
            disabled={!date || org.holidays.includes(date)}
            onClick={() => {
              edit({ holidays: [...org.holidays, date] });
              setDate("");
            }}
          >
            Add closure
          </button>
        </article>
        {org.holidays.map((day) => (
          <button
            key={day}
            type="button"
            className="link"
            onClick={() =>
              edit({ holidays: org.holidays.filter((d) => d !== day) })
            }
          >
            Remove {day}
          </button>
        ))}
        <p>
          FIFO · Token numbering restarts daily per service. Settings do not
          replace existing services.
        </p>
        <button>Save settings</button>
        <p role="status">{message}</p>
      </fieldset>
    </form>
  );
}
