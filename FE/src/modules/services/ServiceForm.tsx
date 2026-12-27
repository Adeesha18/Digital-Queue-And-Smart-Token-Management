import { useState, useEffect } from "react";
import {
  request,
  type Hours,
  type Service,
  type Session,
  type Organization,
} from "../../config/api";
import { HoursEditor } from "./HoursEditor";
import { useSettings } from "../admin/OrganizationSettings";

type Props = {
  service?: Service;
  session: Session;
  save: (body: object) => void;
  cancel: () => void;
};
const days = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
export default function ServiceForm(props: Props) {
  const { data, error } = useSettings(props.session);
  return data ? (
    <Editor {...props} defaults={data.settings} />
  ) : (
    <p role="status">{error || "Loading defaults…"}</p>
  );
}
function Editor({
  service,
  defaults,
  session,
  save,
  cancel,
}: Props & { defaults: Organization }) {
  const [schedule, setSchedule] = useState<Hours[]>(
    () =>
      service?.schedule ??
      [1, 2, 3, 4, 5].map((day) => ({
        day,
        opens: defaults.opens,
        closes: defaults.closes,
        breaks: [],
      })),
  );
  const [day, select] = useState(schedule[0]?.day ?? 1);
  const active = schedule.find((s) => s.day === day);
  const [minutes, setMinutes] = useState(
    service?.estimatedDurationMinutes ?? defaults.defaultMinutes,
  );
  const [limit, setLimit] = useState(service?.dailyTokenLimit ?? 30);
  const [preview, setPreview] = useState("");
  useEffect(() => {
    let valid = true;
    setPreview("");
    if (!active || !minutes) return;
    const timeout = setTimeout(
      () =>
        request<{
          working: number;
          breakMinutes: number;
          capacity: number;
          total: number | null;
        }>("services/capacity", session, {
          hours: active,
          minutes,
          serviceId: service?.serviceId,
        })
          .then((p) => {
            if (valid)
              setPreview(
                p.working +
                  " working minutes · " +
                  p.breakMinutes +
                  " minutes on break · " +
                  p.capacity +
                  " per counter" +
                  (p.total === null
                    ? ""
                    : " · " + p.total + " across counters") +
                  (limit > (p.total ?? p.capacity)
                    ? " — Daily limit exceeds estimated capacity."
                    : ""),
              );
          })
          .catch((e) => {
            if (valid) setPreview(e.message);
          }),
      350,
    );
    return () => {
      valid = false;
      clearTimeout(timeout);
    };
  }, [active, minutes, session, limit, service?.serviceId]);
  return (
    <form
      className="configuration service-editor"
      onSubmit={(e) => {
        e.preventDefault();
        const data = new FormData(e.currentTarget);
        save({
          name: data.get("name"),
          description: data.get("description"),
          prefix: data.get("prefix"),
          dailyTokenLimit: limit,
          estimatedDurationMinutes: minutes,
          appointments: data.has("appointments"),
          schedule,
          openDays: schedule.map((s) => s.day),
          version: service?.version,
        });
      }}
    >
      <h3>{service ? "Edit service" : "New service"}</h3>
      <div className="form-grid">
        <label>
          Service name
          <input
            required
            name="name"
            maxLength={150}
            defaultValue={service?.name}
          />
        </label>
        <label>
          Description
          <input
            name="description"
            maxLength={500}
            defaultValue={service?.description ?? ""}
          />
        </label>
        <label>
          Token prefix
          <input
            name="prefix"
            required
            pattern="[A-Za-z]{1,12}"
            title="1–12 letters"
            defaultValue={service?.prefix ?? ""}
          />
        </label>
        <label>
          Average duration (minutes)
          <input
            type="number"
            min={1}
            max={1440}
            required
            value={minutes || ""}
            onChange={(e) => setMinutes(Number(e.target.value))}
          />
        </label>
        <label>
          Daily token limit
          <input
            type="number"
            min={1}
            max={2147483647}
            required
            value={limit || ""}
            onChange={(e) => setLimit(Number(e.target.value))}
          />
        </label>
      </div>
      <label>
        <input
          type="checkbox"
          name="appointments"
          defaultChecked={service?.appointments ?? defaults.appointments}
        />{" "}
        Allow timed appointments
      </label>
      <h3>Working days</h3>
      <article>
        {days.map((name, i) => (
          <label key={name}>
            <input
              type="checkbox"
              checked={schedule.some((s) => s.day === i)}
              onChange={(e) => {
                if (e.target.checked) {
                  setSchedule([
                    ...schedule,
                    {
                      opens: defaults.opens,
                      closes: defaults.closes,
                      breaks: [],
                      ...active,
                      day: i,
                    },
                  ]);
                  select(i);
                } else {
                  const next = schedule.filter((s) => s.day !== i);
                  setSchedule(next);
                  if (i === day) select(next[0]?.day ?? 1);
                }
              }}
            />
            {name}
          </label>
        ))}
      </article>
      {active ? (
        <>
          <label>
            Editing hours for
            <select
              value={day}
              onChange={(e) => select(Number(e.target.value))}
            >
              {schedule.map((s) => (
                <option key={s.day} value={s.day}>
                  {days[s.day]}
                </option>
              ))}
            </select>
          </label>
          <HoursEditor
            value={active}
            change={(patch) =>
              setSchedule(
                schedule.map((s) => (s.day === day ? { ...s, ...patch } : s)),
              )
            }
          />
          <button
            type="button"
            className="link"
            onClick={() =>
              setSchedule(schedule.map((s) => ({ ...active, day: s.day })))
            }
          >
            Apply hours and breaks to all selected days
          </button>
          <p role="status">
            {days[day]}: {preview}
          </p>
        </>
      ) : (
        <p>Select at least one day.</p>
      )}
      <article>
        <button disabled={!active}>Save service</button>
        <button className="link" type="button" onClick={cancel}>
          Cancel
        </button>
      </article>
    </form>
  );
}
