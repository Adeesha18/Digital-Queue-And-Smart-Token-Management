import {
  weekdays,
  weekdayOrder,
  clock,
  limits,
  organizationSavedEvent,
  methods,
  messages,
} from "../../config/constants";
import { routes } from "../../config/apiurl";
import { useState, useEffect, type FormEvent } from "react";
import {
  request,
  type Settings,
  type Organization,
  type Holiday,
  type Session,
} from "../../config/api";
import { HoursEditor } from "../services/HoursEditor";

function holidayStatus(dateStr: string): { label: string; kind: string } {
  const now = new Date();
  const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(clock.digits, "0")}-${String(now.getDate()).padStart(clock.digits, "0")}`;
  if (dateStr === today) return { label: "Today", kind: "today" };
  return dateStr > today
    ? { label: "Upcoming", kind: "upcoming" }
    : { label: "Past", kind: "past" };
}

function formatDate(dateStr: string): string {
  const [y, m, d] = dateStr.split("-").map(Number);
  if (!y || !m || !d) return dateStr;
  return new Date(y, m - 1, d).toLocaleDateString(undefined, {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
}

export function useSettings(session: Session) {
  const [data, setData] = useState<Settings>();
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true;
    request<Settings>(routes.organizationSettings, session)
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
  const [isError, setIsError] = useState(false);
  const [busy, setBusy] = useState(false);
  const [showDayWise, setShowDayWise] = useState(false);
  const [holidayName, setHolidayName] = useState("");
  const [holidayDate, setHolidayDate] = useState("");
  const [editingDate, setEditingDate] = useState<string | null>(null);
  const [holidayError, setHolidayError] = useState("");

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
    setIsError(false);
  }

  function updateAllDaysTime(key: "opens" | "closes", value: string) {
    const previous = org[key].slice(0, clock.timeLength);
    edit({
      [key]: value,
      workingDays: org.workingDays.map((wd) =>
        wd[key].slice(0, clock.timeLength) === previous
          ? { ...wd, [key]: value }
          : wd,
      ),
    });
  }

  function upsertHoliday() {
    const name = holidayName.trim();
    if (!name || !holidayDate) {
      setHolidayError(messages.missingHoliday);
      return;
    }
    const duplicate = org.holidays.some(
      (h) => h.date === holidayDate && h.date !== editingDate,
    );
    if (duplicate) {
      setHolidayError(messages.duplicateHoliday);
      return;
    }
    const next: Holiday[] = editingDate
      ? org.holidays.map((h) =>
          h.date === editingDate ? { name, date: holidayDate } : h,
        )
      : [...org.holidays, { name, date: holidayDate }];
    next.sort((a, b) => a.date.localeCompare(b.date));
    edit({ holidays: next });
    setHolidayName("");
    setHolidayDate("");
    setEditingDate(null);
    setHolidayError("");
  }

  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setMessage("");
    setIsError(false);
    try {
      const result = await request<Organization>(
        routes.organizationSettings,
        session,
        {
          ...org,
          email: org.email || null,
          phone: org.phone || null,
          opens: org.opens.slice(0, clock.timeLength),
          closes: org.closes.slice(0, clock.timeLength),
          workingDays: org.workingDays.map((wd) => ({
            ...wd,
            opens: wd.opens.slice(0, clock.timeLength),
            closes: wd.closes.slice(0, clock.timeLength),
          })),
        },
        methods.put,
      );
      edit(result);
      window.dispatchEvent(new Event(organizationSavedEvent));
      setMessage(messages.settingsSaved);
    } catch (e) {
      setIsError(true);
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
    max: number = limits.durationMinutes,
  ) {
    const val = String(org[key] ?? "");
    return (
      <label>
        {label}
        <input
          type={type}
          required={required}
          min={type === "number" ? min : undefined}
          max={type === "number" ? max : undefined}
          value={type === "time" ? val.slice(0, clock.timeLength) : val}
          onChange={(e) => {
            const nextVal = e.target.value;
            if (key === "opens" || key === "closes") {
              updateAllDaysTime(key, nextVal);
            } else {
              edit({
                [key]: type === "number" ? Number(nextVal) : nextVal,
              });
            }
          }}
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
            <input readOnly value={org.category} />
          </label>
          {field("description", "Description")}
          {field("address", "Address")}
          {field("phone", "Contact number", "tel")}
          {field("email", "Email", "email")}
          <label>
            Time zone
            <select
              required
              value={org.timeZoneId}
              onChange={(e) => edit({ timeZoneId: e.target.value })}
            >
              {(data.timeZones ?? [org.timeZoneId]).map((tz) => (
                <option key={tz} value={tz}>
                  {tz}
                </option>
              ))}
            </select>
          </label>
        </div>

        <h3>Working hours</h3>
        <div className="inline-days" role="group" aria-label="Working days">
          {weekdayOrder.map((dayIndex) => {
            const dayRow = org.workingDays.find((w) => w.day === dayIndex);
            const checked = !!dayRow?.isOpen;
            return (
              <label key={dayIndex}>
                <input
                  type="checkbox"
                  checked={checked}
                  onChange={(e) =>
                    edit({
                      workingDays: org.workingDays.map((w) =>
                        w.day === dayIndex
                          ? { ...w, isOpen: e.target.checked }
                          : w,
                      ),
                    })
                  }
                />
                {weekdays[dayIndex]}
              </label>
            );
          })}
        </div>

        <div className="form-grid">
          {field("opens", "Opening time", "time", true)}
          {field("closes", "Closing time", "time", true)}
        </div>

        <button
          type="button"
          className="link"
          onClick={() => setShowDayWise((v) => !v)}
        >
          {showDayWise
            ? "− Hide day-wise timings"
            : "+ Configure day-wise timings"}
        </button>

        {showDayWise && (
          <div className="day-timings">
            {weekdayOrder.map((dayIndex) => {
              const row = org.workingDays.find((w) => w.day === dayIndex);
              if (!row) return null;
              return (
                <div className="day-timing-row" key={dayIndex}>
                  <strong>{weekdays[dayIndex]}</strong>
                  {row.isOpen ? (
                    <HoursEditor
                      allowBreaks={false}
                      value={{
                        opens: row.opens,
                        closes: row.closes,
                        breaks: [],
                      }}
                      change={(patch) =>
                        edit({
                          workingDays: org.workingDays.map((w) =>
                            w.day === dayIndex ? { ...w, ...patch } : w,
                          ),
                        })
                      }
                    />
                  ) : (
                    <small>Closed</small>
                  )}
                </div>
              );
            })}
          </div>
        )}

        <h3>Holidays</h3>
        <div className="break-row">
          <label>
            Holiday name
            <input
              type="text"
              maxLength={limits.holidayName}
              placeholder="e.g. Republic Day"
              value={holidayName}
              onChange={(e) => {
                setHolidayName(e.target.value);
                setHolidayError("");
              }}
            />
          </label>
          <label>
            Date
            <input
              type="date"
              aria-label="Holiday date"
              value={holidayDate}
              onChange={(e) => {
                setHolidayDate(e.target.value);
                setHolidayError("");
              }}
            />
          </label>
          <article>
            <button type="button" onClick={upsertHoliday}>
              {editingDate ? "Update holiday" : "+ Add holiday"}
            </button>
            {editingDate && (
              <button
                type="button"
                className="link"
                onClick={() => {
                  setEditingDate(null);
                  setHolidayName("");
                  setHolidayDate("");
                  setHolidayError("");
                }}
              >
                Cancel
              </button>
            )}
          </article>
        </div>
        {holidayError && <p role="alert">{holidayError}</p>}

        {org.holidays.length > 0 ? (
          <div className="data-table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Holiday</th>
                  <th>Date</th>
                  <th>Status</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {org.holidays.map((h) => {
                  const status = holidayStatus(h.date);
                  return (
                    <tr key={h.date}>
                      <td>{h.name}</td>
                      <td>{formatDate(h.date)}</td>
                      <td>
                        <span className={`status-pill ${status.kind}`}>
                          {status.label}
                        </span>
                      </td>
                      <td>
                        <button
                          type="button"
                          className="link"
                          onClick={() => {
                            setEditingDate(h.date);
                            setHolidayName(h.name);
                            setHolidayDate(h.date);
                            setHolidayError("");
                          }}
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          className="link"
                          onClick={() => {
                            edit({
                              holidays: org.holidays.filter(
                                (item) => item.date !== h.date,
                              ),
                            });
                            if (editingDate === h.date) {
                              setEditingDate(null);
                              setHolidayName("");
                              setHolidayDate("");
                            }
                          }}
                        >
                          Remove
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        ) : (
          <p>No holidays configured.</p>
        )}

        <h3>Booking and token rules</h3>
        <div className="form-grid">
          {field(
            "advanceDays",
            "Maximum advance booking (days)",
            "number",
            true,
            0,
            limits.advanceDays,
          )}
          {field(
            "padding",
            "Token number padding",
            "number",
            true,
            1,
            limits.tokenDigits,
          )}
          {field("prefix", "Organization prefix (optional)")}
          <label>
            Appointment booking
            <select
              value={org.appointments ? "enabled" : "disabled"}
              onChange={(e) =>
                edit({ appointments: e.target.value === "enabled" })
              }
            >
              <option value="enabled">Enabled</option>
              <option value="disabled">Disabled</option>
            </select>
          </label>
        </div>
        <p>
          FIFO · Token numbering restarts daily per service. Average service
          duration is configured individually on each service.
        </p>
        <button>Save changes</button>
        {message && <p role={isError ? "alert" : "status"}>{message}</p>}
      </fieldset>
    </form>
  );
}
