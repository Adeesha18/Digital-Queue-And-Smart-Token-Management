import {
  weekdays,
  weekdayOrder,
  clock,
  defaults as serviceDefaults,
  limits,
  timingMs,
} from "../../config/constants";
import { routes } from "../../config/apiurl";
import { useState, useEffect } from "react";
import {
  request,
  formatMinutes,
  formatTime12h,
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

type CapacityResult = {
  working: number;
  totalMinutes: number;
  breakMinutes: number;
  capacity: number;
  total: number | null;
};

export default function ServiceForm(props: Props) {
  const { data, error } = useSettings(props.session);
  return data ? (
    <Editor {...props} defaults={data.settings} />
  ) : (
    <p role="status">{error || "Loading organization hours…"}</p>
  );
}

function Editor({
  service,
  defaults,
  session,
  save,
  cancel,
}: Props & { defaults: Organization }) {
  const orgOpenDays = defaults.workingDays.filter((w) => w.isOpen);
  const [inheritOrg, setInheritOrg] = useState(
    service?.inheritOrganizationHours ?? true,
  );
  const [schedule, setSchedule] = useState<Hours[]>(() => {
    if (service?.schedule.length) return service.schedule;
    return orgOpenDays.map((w) => ({
      day: w.day,
      opens: w.opens.slice(0, clock.timeLength),
      closes: w.closes.slice(0, clock.timeLength),
      breaks: [],
    }));
  });
  const [day, select] = useState(
    schedule[0]?.day ?? orgOpenDays[0]?.day ?? weekdayOrder[0],
  );
  const active = schedule.find((s) => s.day === day);
  const orgDay = defaults.workingDays.find((w) => w.day === day);
  const [minutes, setMinutes] = useState(
    service?.estimatedDurationMinutes ?? serviceDefaults.durationMinutes,
  );
  const [limit, setLimit] = useState(
    service?.dailyTokenLimit ?? serviceDefaults.dailyTokenLimit,
  );
  const [capacity, setCapacity] = useState<CapacityResult | null>(null);
  const [previewError, setPreviewError] = useState("");

  function toggleInherit(checked: boolean) {
    setInheritOrg(checked);
    if (checked) {
      const next = orgOpenDays.map((w) => {
        const existing = schedule.find((s) => s.day === w.day);
        return {
          day: w.day,
          opens: w.opens.slice(0, clock.timeLength),
          closes: w.closes.slice(0, clock.timeLength),
          breaks: existing?.breaks ?? [],
        };
      });
      setSchedule(next);
      if (!next.some((s) => s.day === day))
        select(next[0]?.day ?? weekdayOrder[0]);
    }
  }

  useEffect(() => {
    let valid = true;
    setPreviewError("");
    if (!active || !minutes) {
      setCapacity(null);
      return;
    }
    const timeout = setTimeout(
      () =>
        request<CapacityResult>(routes.capacity, session, {
          hours: {
            ...active,
            opens: active.opens.slice(0, clock.timeLength),
            closes: active.closes.slice(0, clock.timeLength),
            breaks: active.breaks.map((b) => ({
              ...b,
              start: b.start.slice(0, clock.timeLength),
              end: b.end.slice(0, clock.timeLength),
            })),
          },
          minutes,
          serviceId: service?.serviceId,
        })
          .then((p) => {
            if (valid) setCapacity(p);
          })
          .catch((e) => {
            if (valid) {
              setCapacity(null);
              setPreviewError((e as Error).message);
            }
          }),
      timingMs.capacityDebounce,
    );
    return () => {
      valid = false;
      clearTimeout(timeout);
    };
  }, [active, minutes, session, service?.serviceId]);

  return (
    <form
      className="configuration service-editor"
      onSubmit={(e) => {
        e.preventDefault();
        const data = new FormData(e.currentTarget);
        const payloadSchedule = schedule.map((s) => ({
          ...s,
          opens: s.opens.slice(0, clock.timeLength),
          closes: s.closes.slice(0, clock.timeLength),
          breaks: s.breaks.map((b) => ({
            ...b,
            start: b.start.slice(0, clock.timeLength),
            end: b.end.slice(0, clock.timeLength),
          })),
        }));
        save({
          name: data.get("name"),
          description: data.get("description"),
          prefix: data.get("prefix"),
          dailyTokenLimit: limit,
          estimatedDurationMinutes: minutes,
          appointments: data.has("appointments"),
          inheritOrganizationHours: inheritOrg,
          schedule: payloadSchedule,
          openDays: payloadSchedule.map((s) => s.day),
          version: service?.version,
        });
      }}
    >
      <h3>{service ? "Edit service" : "Add service"}</h3>
      <div className="form-grid">
        <label>
          Service name *
          <input
            required
            name="name"
            maxLength={limits.name}
            defaultValue={service?.name}
          />
        </label>
        <label>
          Description
          <input
            name="description"
            maxLength={limits.description}
            defaultValue={service?.description ?? ""}
          />
        </label>
        <label>
          Token prefix *
          <input
            name="prefix"
            required
            pattern={limits.servicePrefix}
            title="1–12 letters"
            defaultValue={service?.prefix ?? ""}
          />
        </label>
        <label>
          Daily token limit *
          <input
            type="number"
            min={1}
            max={limits.dailyTokenLimit}
            required
            value={limit || ""}
            onChange={(e) => setLimit(Number(e.target.value))}
          />
        </label>
        <label>
          Average service duration (minutes) *
          <input
            type="number"
            min={1}
            max={limits.durationMinutes}
            required
            value={minutes || ""}
            onChange={(e) => setMinutes(Number(e.target.value))}
          />
        </label>
      </div>
      <label>
        <input
          type="checkbox"
          name="appointments"
          defaultChecked={service?.appointments ?? defaults.appointments}
        />{" "}
        Enable appointment booking
      </label>

      <h3>Working hours</h3>
      <label>
        <input
          type="checkbox"
          checked={inheritOrg}
          onChange={(e) => toggleInherit(e.target.checked)}
        />{" "}
        Use organization working hours
      </label>

      <div
        className="inline-days"
        role="group"
        aria-label="Service working days"
      >
        {weekdayOrder.map((i) => {
          const orgRow = defaults.workingDays.find((w) => w.day === i);
          const orgOpen = !!orgRow?.isOpen;
          const checked = schedule.some((s) => s.day === i);
          return (
            <label key={i}>
              <input
                type="checkbox"
                disabled={inheritOrg || !orgOpen}
                checked={checked}
                onChange={(e) => {
                  if (e.target.checked) {
                    setSchedule([
                      ...schedule,
                      {
                        day: i,
                        opens: (orgRow?.opens ?? defaults.opens).slice(
                          0,
                          clock.timeLength,
                        ),
                        closes: (orgRow?.closes ?? defaults.closes).slice(
                          0,
                          clock.timeLength,
                        ),
                        breaks: active?.breaks ? [...active.breaks] : [],
                      },
                    ]);
                    select(i);
                  } else {
                    const next = schedule.filter((s) => s.day !== i);
                    setSchedule(next);
                    if (i === day)
                      select(
                        next[0]?.day ?? orgOpenDays[0]?.day ?? weekdayOrder[0],
                      );
                  }
                }}
              />
              {weekdays[i]}
            </label>
          );
        })}
      </div>

      {active ? (
        <>
          <label>
            Editing {inheritOrg ? "breaks" : "hours and breaks"} for
            <select
              value={day}
              onChange={(e) => select(Number(e.target.value))}
            >
              {weekdayOrder
                .filter((i) => schedule.some((s) => s.day === i))
                .map((i) => (
                  <option key={i} value={i}>
                    {weekdays[i]}
                  </option>
                ))}
            </select>
          </label>
          {orgDay?.isOpen && (
            <small className="field-hint">
              Organization hours on {weekdays[day]}:{" "}
              {formatTime12h(orgDay.opens)} – {formatTime12h(orgDay.closes)}
            </small>
          )}
          <HoursEditor
            value={active}
            hoursDisabled={inheritOrg}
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
              setSchedule(
                schedule.map((s) =>
                  inheritOrg
                    ? { ...s, breaks: active.breaks.map((b) => ({ ...b })) }
                    : {
                        ...active,
                        day: s.day,
                        breaks: active.breaks.map((b) => ({ ...b })),
                      },
                ),
              )
            }
          >
            {inheritOrg
              ? "Apply breaks to all open days"
              : "Apply hours and breaks to all selected days"}
          </button>

          <section className="capacity-preview" aria-label="Capacity preview">
            <h4>Capacity preview ({weekdays[day]})</h4>
            {previewError ? (
              <p role="alert">{previewError}</p>
            ) : capacity ? (
              <>
                <div className="info-rows">
                  <div>
                    <span>Working time</span>
                    <strong>{formatMinutes(capacity.totalMinutes)}</strong>
                  </div>
                  <div>
                    <span>Total breaks</span>
                    <strong>{formatMinutes(capacity.breakMinutes)}</strong>
                  </div>
                  <div>
                    <span>Effective working time</span>
                    <strong>{formatMinutes(capacity.working)}</strong>
                  </div>
                  <div>
                    <span>Average duration</span>
                    <strong>{formatMinutes(minutes)}</strong>
                  </div>
                  <div>
                    <span>Capacity per counter</span>
                    <strong>{capacity.capacity} customers</strong>
                  </div>
                  {capacity.total !== null && (
                    <div>
                      <span>Across active counters</span>
                      <strong>{capacity.total} customers</strong>
                    </div>
                  )}
                </div>
                {limit > (capacity.total ?? capacity.capacity) && (
                  <p className="warn-text">
                    Daily token limit ({limit}) exceeds estimated capacity (
                    {capacity.total ?? capacity.capacity}).
                  </p>
                )}
              </>
            ) : (
              <p role="status">Calculating capacity…</p>
            )}
          </section>
        </>
      ) : (
        <p>Select at least one working day.</p>
      )}

      <article>
        <button className="link" type="button" onClick={cancel}>
          Cancel
        </button>
        <button disabled={!active}>Save service</button>
      </article>
    </form>
  );
}
