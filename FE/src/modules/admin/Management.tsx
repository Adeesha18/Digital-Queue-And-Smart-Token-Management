import { useEffect, useState, type FormEvent } from "react";
import {
  request,
  type Counter,
  type Service,
  type ServicePerformance,
  type Session,
} from "../../config/api";
import type { Permissions } from "../../hooks/usePermissions";
import { CounterEditor } from "../services/HoursEditor";
import ServiceEditor from "../services/ServiceEditor";
import "./management.css";

type Staff = {
  userId: number;
  name: string;
  email: string;
  isActive: boolean;
  counterIds: number[];
};
type Props = { tab: string; session: Session; permissions: Permissions };

export default function Management({ tab, session, permissions }: Props) {
  const [services, setServices] = useState<Service[]>([]);
  const [performance, setPerformance] = useState<ServicePerformance[]>([]);
  const [counters, setCounters] = useState<Counter[]>([]);
  const [staff, setStaff] = useState<Staff[]>([]);
  const [selected, select] = useState(0);
  const [revision, reload] = useState(0);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [failed, setFailed] = useState(false);
  const service = services.find((s) => s.serviceId === selected);
  const person = staff.find((s) => s.userId === selected);
  const access = tab === "Staff" ? permissions.staff : permissions.counters;

  useEffect(() => {
    let active = true;
    async function load() {
      const list = await request<Service[]>("services", session);
      if (!active) return;
      const desks =
        tab === "Staff"
          ? list
          : tab === "Counters"
            ? list.filter((s) => s.serviceId === selected)
            : [];
      const groups = await Promise.all(
        desks.map((s) =>
          request<Counter[]>("services/" + s.serviceId + "/counters", session),
        ),
      );
      const people =
        tab === "Staff" ? await request<Staff[]>("staff", session) : [];
      const metrics =
        tab === "Services" && permissions.services.canWrite
          ? await request<ServicePerformance[]>("services/performance", session).catch(() => [])
          : [];
      if (!active) return;
      setServices(list);
      setPerformance(metrics);
      setCounters(groups.flat());
      setStaff(people);
      setLoading(false);
    }
    load().catch((e) => {
      if (active) {
        setFailed(true);
        setError(e.message);
        setLoading(false);
      }
    });
    return () => {
      active = false;
    };
  }, [session, revision, tab, tab === "Counters" ? selected : 0]);

  function refresh(id: number, message: string) {
    select(id);
    setNotice(message);
    setError("");
    setFailed(false);
    setLoading(true);
    reload((n) => n + 1);
  }
  function choose(id: number) {
    setError("");
    setNotice("");
    if (tab === "Counters") setLoading(true);
    select(id);
  }
  async function save(
    path: string,
    body: object,
    message: string,
    method = "POST",
  ) {
    setSaving(true);
    setError("");
    setNotice("");
    try {
      const result = await request<Staff | Counter>(
        path,
        session,
        body,
        method,
      );
      refresh("userId" in result ? result.userId : result.serviceId, message);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setSaving(false);
    }
  }
  function toggle(path: string, active: boolean) {
    if (
      active &&
      !confirm(
        "Deactivate this " +
          (tab === "Staff" ? "staff account" : "counter") +
          "?",
      )
    )
      return;
    save(
      path + "/status",
      { isActive: !active },
      active ? "Deactivated." : "Reactivated.",
      "PATCH",
    );
  }
  function createStaff(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const fields = new FormData(e.currentTarget);
    save(
      "staff",
      {
        name: fields.get("name"),
        email: fields.get("email"),
        password: fields.get("password"),
      },
      "Staff created. Select counters below to grant access.",
    );
  }
  function assign(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!person) return;
    const counterIds = new FormData(e.currentTarget)
      .getAll("counter")
      .map(Number);
    const removed = person.counterIds.filter((id) => !counterIds.includes(id));
    if (
      removed.length &&
      !confirm(
        "Remove " +
          removed.length +
          " existing counter assignment(s) and save the selected counters?",
      )
    )
      return;
    save(
      "staff/" + person.userId + "/counters",
      { counterIds },
      "Assignments saved.",
      "PUT",
    );
  }
  return (
    <div className="management">
      <h2>{tab} management</h2>
      {error && <p role="alert">{error}</p>}
      <p role="status">
        {loading ? "Loading..." : saving ? "Saving..." : notice}
      </p>
      {failed ? (
        <button onClick={() => refresh(selected, "")}>Retry</button>
      ) : (
        !loading && (
          <fieldset disabled={saving}>
            {tab !== "Staff" && (
              <label>
                Service
                <select
                  value={selected}
                  onChange={(e) => choose(Number(e.target.value))}
                >
                  <option value={0}>Choose a service</option>
                  {services.map((s) => (
                    <option key={s.serviceId} value={s.serviceId}>
                      {s.name}
                      {!s.isActive ? " (disabled)" : ""}
                    </option>
                  ))}
                </select>
              </label>
            )}
            {tab === "Services" && (
              <>
                <ServiceEditor
                  key={selected}
                  session={session}
                  service={service}
                  access={permissions.services}
                  saved={(id) =>
                    refresh(
                      id,
                      "Service saved. Manage its providers in Counters.",
                    )
                  }
                />
                {performance.length > 0 && (
                  <section aria-label="Service performance">
                    <h3>Service performance</h3>
                    <div className="data-table-wrap">
                      <table className="data-table">
                        <thead>
                          <tr>
                            <th>Service</th>
                            <th>Configured avg</th>
                            <th>Actual avg</th>
                            <th>Active counters</th>
                            <th>Waiting</th>
                          </tr>
                        </thead>
                        <tbody>
                          {performance.map((row) => (
                            <tr
                              key={row.serviceId}
                              className={`clickable${row.serviceId === selected ? " selected" : ""}`}
                              onClick={() => choose(row.serviceId)}
                            >
                              <td>
                                {row.name}
                                {!row.isActive ? " (disabled)" : ""}
                              </td>
                              <td>{row.configuredMinutes} min</td>
                              <td>
                                {row.actualAverageMinutes !== null
                                  ? `${row.actualAverageMinutes} min`
                                  : `— (${row.sampleCount}/5 samples)`}
                              </td>
                              <td>{row.activeCounters}</td>
                              <td>{row.waitingCount}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </section>
                )}
              </>
            )}
            {tab === "Counters" &&
              (!service ? (
                <p>
                  Select a service to view its counters. Create a service first
                  in Services if needed.
                </p>
              ) : (
                <>
                  {service.isActive && access.canWrite ? (
                    <form
                      className="service-editor"
                      onSubmit={(e) => {
                        e.preventDefault();
                        const name = new FormData(e.currentTarget).get("name");
                        save(
                          "counters",
                          { name, serviceId: selected },
                          "Counter created. Assign it to a team member in Staff.",
                        );
                      }}
                    >
                      <label>
                        Counter or provider name
                        <input
                          name="name"
                          required
                          maxLength={100}
                          pattern=".*\S.*"
                        />
                      </label>
                      <button>Create counter</button>
                    </form>
                  ) : (
                    <p>Reactivate this service to create counters.</p>
                  )}
                  <h3>Service counters</h3>
                  {!counters.length && <p>No counters yet.</p>}
                  {counters.map((c) => (
                    <article key={c.counterId}>
                      <div>
                        <strong>{c.name}</strong> <small>#{c.counterId}</small>
                      </div>
                      {access.canUpdate && (
                        <CounterEditor
                          key={c.version}
                          session={session}
                          counter={c}
                          saved={() =>
                            refresh(selected, "Counter hours saved.")
                          }
                        />
                      )}
                      <span>{c.isActive ? "Active" : "Disabled"}</span>
                      {(c.isActive ? access.canDelete : access.canUpdate) && (
                        <button
                          className="link"
                          onClick={() =>
                            toggle("counters/" + c.counterId, c.isActive)
                          }
                        >
                          {c.isActive ? "Disable" : "Reactivate"}
                        </button>
                      )}
                    </article>
                  ))}
                </>
              ))}
            {tab === "Staff" && (
              <>
                {access.canWrite && (
                  <details>
                    <summary>New staff account</summary>
                    <form className="service-editor" onSubmit={createStaff}>
                      <label>
                        Full name
                        <input
                          name="name"
                          required
                          maxLength={150}
                          pattern=".*\S.*"
                        />
                      </label>
                      <label>
                        Email address
                        <input
                          name="email"
                          type="email"
                          required
                          maxLength={254}
                        />
                      </label>
                      <label>
                        Password (10-128 characters)
                        <input
                          name="password"
                          type="password"
                          autoComplete="new-password"
                          required
                          minLength={10}
                          maxLength={128}
                        />
                      </label>
                      <button>Create staff account</button>
                    </form>
                  </details>
                )}
                <label>
                  Staff member
                  <select
                    value={selected}
                    onChange={(e) => choose(Number(e.target.value))}
                  >
                    <option value={0}>
                      {staff.length
                        ? "Choose a staff member"
                        : "No staff accounts yet"}
                    </option>
                    {staff.map((s) => (
                      <option key={s.userId} value={s.userId}>
                        {s.name} - {s.email}
                        {s.isActive ? "" : " (inactive)"}
                      </option>
                    ))}
                  </select>
                </label>
                {person && (
                  <>
                    <article>
                      <div>
                        <strong>{person.name}</strong>
                        <br />
                        <small>{person.email}</small>
                      </div>
                      {(person.isActive
                        ? access.canDelete
                        : access.canUpdate) && (
                        <button
                          className="link"
                          onClick={() =>
                            toggle("staff/" + selected, person.isActive)
                          }
                        >
                          {person.isActive
                            ? "Deactivate staff"
                            : "Reactivate staff"}
                        </button>
                      )}
                    </article>
                    <h3>Counter assignments</h3>
                    <p>
                      Each selected counter grants access to its service.
                      Uncheck a counter to remove access.
                    </p>
                    {!person.isActive && (
                      <p>Reactivate this account to change assignments.</p>
                    )}
                    {!counters.length && (
                      <p>Create counters in Counters before assigning staff.</p>
                    )}
                    <form
                      key={person.userId}
                      className="assignments"
                      onSubmit={assign}
                    >
                      {services.map((s) => {
                        const group = counters.filter(
                          (c) => c.serviceId === s.serviceId,
                        );
                        if (!group.length) return null;
                        return (
                          <fieldset key={s.serviceId}>
                            <legend>
                              {s.name}
                              {!s.isActive ? " (service disabled)" : ""}
                            </legend>
                            {group.map((c) => {
                              const assigned = person.counterIds.includes(
                                c.counterId,
                              );
                              return (
                                <label key={c.counterId}>
                                  <input
                                    type="checkbox"
                                    name="counter"
                                    value={c.counterId}
                                    disabled={
                                      !person.isActive ||
                                      !access.canUpdate ||
                                      !c.isActive ||
                                      (!s.isActive && !assigned)
                                    }
                                    defaultChecked={assigned && c.isActive}
                                  />
                                  {c.name} #{c.counterId}
                                  {!c.isActive
                                    ? assigned
                                      ? " (disabled - removed on save)"
                                      : " (disabled)"
                                    : ""}
                                </label>
                              );
                            })}
                          </fieldset>
                        );
                      })}
                      {person.isActive &&
                        access.canUpdate &&
                        counters.length > 0 && (
                          <button>Save assignments</button>
                        )}
                    </form>
                  </>
                )}
              </>
            )}
          </fieldset>
        )
      )}
    </div>
  );
}
