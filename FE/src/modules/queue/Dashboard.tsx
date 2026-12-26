import { useState, useEffect } from "react";
import {
  request,
  type Session,
  type Service,
  type Ticket,
  type Counter,
} from "../../config/api";
import { usePermissions, type Permissions } from "../../hooks/usePermissions";
import Management from "../admin/Management";

export default function Dashboard({ session }: { session: Session }) {
  const [tab, setTab] = useState("Queue");
  const { permissions, error, retry } = usePermissions(session);
  if (error)
    return (
      <p role="alert">
        {error}
        <button onClick={retry}>Retry</button>
      </p>
    );
  if (!permissions) return <p>Loading permissions...</p>;
  if (!permissions.services.canRead) return <p>Access denied.</p>;
  const tabs = ["Queue"];
  if (permissions.services.canWrite || permissions.services.canUpdate)
    tabs.push("Services");
  if (permissions.counters.canRead && permissions.counters.canWrite)
    tabs.push("Counters");
  if (permissions.staff.canRead && permissions.counters.canRead)
    tabs.push("Staff");
  return (
    <>
      {tabs.length > 1 && (
        <nav aria-label="Administration" className="portal admin-tabs">
          {tabs.map((name) => (
            <button
              key={name}
              aria-pressed={tab === name}
              onClick={() => setTab(name)}
            >
              {name}
            </button>
          ))}
        </nav>
      )}
      {tab === "Queue" || !tabs.includes(tab) ? (
        <QueueWorkspace session={session} permissions={permissions} />
      ) : (
        <Management
          key={tab}
          tab={tab}
          session={session}
          permissions={permissions}
        />
      )}
    </>
  );
}

function QueueWorkspace({
  session,
  permissions,
}: {
  session: Session;
  permissions: Permissions;
}) {
  const [customer, setCustomer] = useState(!permissions.queue.canRead);
  const [remaining, setRemaining] = useState<number>();
  const [time, setTime] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [report, setReport] = useState<{
    totalIssued: number;
    counts: Record<string, number>;
  }>();
  const [today, setToday] = useState(new Date().toLocaleDateString("sv-SE"));
  const [counterId, setCounterId] = useState(0);
  const operate = !customer && permissions.queue.canUpdate;
  const [services, setServices] = useState<Service[]>([]);
  const [counters, setCounters] = useState<Counter[]>([]);
  const [tickets, setTickets] = useState<Ticket[]>([]);
  const [choice, select] = useState(0);
  const [date, setDate] = useState(() => (customer ? "" : today));
  const [page, setPage] = useState(1);
  const [revision, refresh] = useState(0);
  const [error, setError] = useState("");
  const [message, notify] = useState("");
  const [busy, setBusy] = useState(false);
  const [catalogLoading, setCatalogLoading] = useState(true);
  const [catalogError, setCatalogError] = useState("");
  const [ticketsLoading, setTicketsLoading] = useState(false);
  const [ticketsError, setTicketsError] = useState("");
  const queuePage = customer ? 1 : page;
  const counter = counters.find(
    (c) => c.counterId === counterId && c.serviceId === choice,
  );
  const serviceId = choice;

  useEffect(() => {
    if (!customer) return;
    let active = true;
    setTicketsLoading(true);
    setTicketsError("");
    request<Ticket[]>("tokens/me?page=" + page, session)
      .then((rows) => {
        if (active) setTickets(rows);
      })
      .catch((e) => {
        if (active) setTicketsError(e.message);
      })
      .finally(() => {
        if (active) setTicketsLoading(false);
      });
    return () => {
      active = false;
    };
  }, [session, customer, page, revision]);

  useEffect(() => {
    let active = true;
    async function load() {
      setReport(undefined);
      setCatalogLoading(true);
      setCatalogError("");
      setRemaining(undefined);
      setCounters([]);
      if (!customer) setTickets([]);
      const list = await request<Service[]>("services", session);
      if (!active) return;
      setServices(list);
      const id = list.find((s) => s.serviceId === choice)?.serviceId;
      if (customer) {
        const bookingWindow = await request<{ today: string }>(
          "services/booking-window",
          session,
        );
        if (!active) return;
        setToday(bookingWindow.today);
        if (
          date < bookingWindow.today ||
          date > lastBookingDate(bookingWindow.today)
        ) {
          setTime("");
          setDate(bookingWindow.today);
          return;
        }
        if (!id) return;
        const catalog = await request<{
          remaining: number;
          providers: Counter[];
        }>("services/" + id + "/providers?date=" + date, session);
        if (!active) return;
        setRemaining(catalog.remaining);
        setCounters(
          catalog.providers.map((c) => ({
            ...c,
            serviceId: id,
            isActive: true,
          })),
        );
        return;
      }
      if (id && permissions.counters.canRead) {
        const desks = await request<Counter[]>(
          "services/" + id + "/counters",
          session,
        );
        if (!active) return;
        setCounters(desks);
      }
      const path = id
        ? "services/" + id + "/queue?date=" + date + "&page=" + queuePage
        : null;
      const rows = path ? await request<Ticket[]>(path, session) : [];
      if (active) setTickets(rows);
      if (permissions.reports.canRead && date) {
        const summary = await request<{
          totalIssued: number;
          counts: Record<string, number>;
        }>(
          "reports/daily?date=" + date + (id ? "&serviceId=" + id : ""),
          session,
        );
        if (active) setReport(summary);
      }
    }
    load()
      .catch((e) => {
        if (active) setCatalogError(e.message);
      })
      .finally(() => {
        if (active) setCatalogLoading(false);
      });
    return () => {
      active = false;
    };
  }, [session, choice, date, queuePage, revision, permissions, customer]);

  useEffect(() => {
    if (customer && !catalogLoading && !catalogError && counterId && !counter) {
      setCounterId(0);
      setTime("");
    }
  }, [customer, catalogLoading, catalogError, counterId, counter]);

  useEffect(() => {
    if (busy || (!customer && !choice)) return;
    const timer = setInterval(() => {
      if (
        !document.hidden &&
        !document.activeElement?.matches("input,select,textarea")
      )
        refresh((n) => n + 1);
    }, 30000);
    return () => clearInterval(timer);
  }, [busy, customer, choice]);

  async function run(action: () => Promise<string>) {
    setBusy(true);
    setError("");
    notify("");
    try {
      notify(await action());
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  function post(path: string, body: object = {}) {
    return run(async () => {
      const ticket = await request<Ticket>(path, session, body);
      setPage(1);
      refresh((n) => n + 1);
      return "Token #" + ticket.tokenNumber + " · " + ticket.status;
    });
  }
  const [tracked, track] = useState<number>();
  const [position, setPosition] = useState("");
  useEffect(() => {
    setPosition("");
    if (!tracked || !customer) return;
    let active = true;
    let timer: ReturnType<typeof setTimeout> | undefined;
    async function update() {
      try {
        const t = await request<{
          token: Ticket;
          position: number | null;
          customersAhead: number | null;
          approximateMinutes: number | null;
        }>("tokens/" + tracked + "/position", session);
        if (active)
          setPosition(
            "Token #" +
              t.token.tokenNumber +
              " \u00b7 " +
              t.token.status +
              (t.position != null
                ? " \u00b7 Position " +
                  t.position +
                  " \u00b7 " +
                  t.customersAhead +
                  " ahead"
                : "") +
              (t.approximateMinutes != null
                ? " \u00b7 About " + Math.ceil(t.approximateMinutes) + " min"
                : ""),
          );
      } catch (e) {
        if (active) setPosition((e as Error).message);
      } finally {
        if (active) timer = setTimeout(update, 10000);
      }
    }
    update();
    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [session, tracked, customer]);
  return (
    <>
      <p className="eyebrow">
        {customer
          ? "Patient portal"
          : session.role === "Staff"
            ? "Provider portal"
            : "Administration"}{" "}
        &middot; {session.role}
      </p>
      {report && (
        <div className="metrics">
          {Object.entries({ Total: report.totalIssued, ...report.counts }).map(
            ([name, n]) => (
              <div key={name}>
                {name}
                <strong>{n}</strong>
              </div>
            ),
          )}
        </div>
      )}
      {permissions.queue.canRead && permissions.bookings.canRead && (
        <button
          className="link"
          disabled={busy}
          onClick={() => {
            track(undefined);
            setTickets([]);
            setTicketsLoading(!customer);
            setTicketsError("");
            setCustomer(!customer);
            select(0);
            setPage(1);
            setCounterId(0);
            notify("");
          }}
        >
          {customer ? "Manage queue" : "My bookings"}
        </button>
      )}
      <h2>{customer ? "Book an appointment" : "Queue control"}</h2>
      <fieldset disabled={busy || catalogLoading}>
        <article>
          <select
            aria-label="Service"
            value={choice}
            onChange={(e) => {
              setTime("");
              select(Number(e.target.value));
              setCounterId(0);
              if (!customer) setPage(1);
              notify("");
            }}
          >
            <option value={0}>Choose a service</option>
            {services
              .filter((s) => !customer || s.isActive)
              .map((s) => (
                <option key={s.serviceId} value={s.serviceId}>
                  {s.name}
                  {!s.isActive ? " (disabled)" : ""}
                </option>
              ))}
          </select>
          {(operate || customer) && choice !== 0 && (
            <select
              aria-label="Provider"
              value={counter?.counterId ?? 0}
              onChange={(e) => {
                setTime("");
                setCounterId(Number(e.target.value));
              }}
            >
              <option value={0}>
                {customer ? "Any provider - FIFO" : "Choose a provider"}
              </option>
              {counters
                .filter((c) => c.isActive)
                .map((c) => (
                  <option key={c.counterId} value={c.counterId}>
                    {c.name}
                  </option>
                ))}
            </select>
          )}
          {customer && counter && (
            <select
              aria-label="Appointment time"
              value={time}
              onChange={(e) => setTime(e.target.value)}
            >
              <option value="">
                {counter.slots?.length ? "Choose time" : "No slots left"}
              </option>
              {counter.slots?.map((slot) => (
                <option key={slot} value={slot}>
                  {slot.slice(0, 5)}
                </option>
              ))}
            </select>
          )}
          <input
            max={customer ? lastBookingDate(today) : undefined}
            min={customer ? today : undefined}
            aria-label="Queue date"
            type="date"
            value={date}
            onChange={(e) => {
              setTime("");
              setDate(e.target.value);
              if (!customer) setPage(1);
              notify("");
            }}
          />
          {customer && permissions.bookings.canWrite && (
            <button
              disabled={
                !remaining ||
                !serviceId ||
                !date ||
                (!!counter && !counter.slots?.includes(time))
              }
              onClick={() =>
                post("tokens", {
                  serviceId,
                  bookingDate: date,
                  ...(counter
                    ? { providerId: counter.counterId, appointmentTime: time }
                    : {}),
                })
              }
            >
              Book appointment
            </button>
          )}
          {operate && permissions.queue.canWrite && (
            <button
              disabled={
                !counter ||
                !!counter.currentTokenId ||
                date !== new Date().toLocaleDateString("sv-SE")
              }
              onClick={() => post("counters/" + counterId + "/call-next")}
            >
              Call next
            </button>
          )}
        </article>
        {customer && choice !== 0 && !catalogLoading && !catalogError && (
          <p>
            {remaining
              ? remaining + " bookings remaining for this date"
              : "Closed or fully booked"}
          </p>
        )}
        {catalogError && <p role="alert">{catalogError}</p>}
        {catalogLoading && <p role="status">Loading services...</p>}
      </fieldset>
      <fieldset disabled={busy || (!customer && catalogLoading)}>
        {customer && tracked && (
          <article className="tracking" role="status">
            {position || "Checking position..."}
            <button className="link" onClick={() => track(undefined)}>
              Stop tracking
            </button>
          </article>
        )}
        {error && <p role="alert">{error}</p>}
        {customer && ticketsError && <p role="alert">{ticketsError}</p>}
        {customer && ticketsLoading && (
          <p role="status">Loading appointments...</p>
        )}
        <p role="status">{busy ? "Loading…" : message}</p>
        <header>
          <h3>{customer ? "My appointments" : "Tokens"}</h3>
          <button
            className="link"
            onClick={() => {
              notify("");
              refresh((n) => n + 1);
            }}
          >
            Refresh
          </button>
        </header>
        <article>
          <input
            type="search"
            placeholder="Search this page"
            aria-label="Search appointments"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select
            aria-label="Status"
            value={status}
            onChange={(e) => setStatus(e.target.value)}
          >
            <option value="">All statuses</option>
            {[
              "Booked",
              "Waiting",
              "Called",
              "InService",
              "Completed",
              "Skipped",
              "Cancelled",
            ].map((s) => (
              <option key={s}>{s}</option>
            ))}
          </select>
        </article>
        {!busy &&
          !(customer
            ? ticketsLoading || ticketsError
            : catalogLoading || catalogError) &&
          !tickets.length && (
            <p>
              {customer || choice
                ? "No tokens on this page."
                : "Make a selection to see the queue."}
            </p>
          )}
        {tickets
          .filter(
            (t) =>
              (!status || status === t.status) &&
              (customer ||
                !counter ||
                !t.providerId ||
                t.providerId === counterId) &&
              [
                t.tokenNumber,
                t.patientName,
                t.providerName,
                t.bookingDate,
                services.find((s) => s.serviceId === t.serviceId)?.name,
              ]
                .join(" ")
                .toLowerCase()
                .includes(search.trim().toLowerCase()),
          )
          .map((t) => {
            const path = "tokens/" + t.tokenId + "/";
            const assigned = operate && counter?.currentTokenId === t.tokenId;
            return (
              <article key={t.tokenId}>
                <strong>#{t.tokenNumber}</strong>
                <div>
                  {services.find((s) => s.serviceId === t.serviceId)?.name}
                  <br />
                  {t.patientName && <strong>{t.patientName} &middot; </strong>}
                  <small>
                    {t.bookingDate} {t.appointmentTime?.slice(0, 5)}{" "}
                    {t.providerName ??
                      counters.find((c) => c.counterId === t.providerId)?.name}
                  </small>
                </div>
                <b className="badge">
                  {t.status}
                  {t.counterId ? " · Counter " + t.counterId : ""}
                </b>
                {customer && (
                  <button className="link" onClick={() => track(t.tokenId)}>
                    Track
                  </button>
                )}
                {permissions.bookings.canDelete &&
                  ["Booked", "Waiting"].includes(t.status) && (
                    <button
                      className="link"
                      onClick={() => {
                        if (!customer) {
                          const reason = prompt("Reason for cancellation");
                          if (reason?.trim()) post(path + "cancel", { reason });
                          return;
                        }
                        if (confirm("Cancel token #" + t.tokenNumber + "?"))
                          post(path + "cancel");
                      }}
                    >
                      Cancel
                    </button>
                  )}
                {assigned && t.status === "Called" && (
                  <>
                    <button onClick={() => post(path + "start")}>Start</button>
                    <button
                      className="link"
                      onClick={() => {
                        const reason = prompt("Reason for skipping");
                        if (reason?.trim()) post(path + "skip", { reason });
                      }}
                    >
                      Skip
                    </button>
                  </>
                )}
                {assigned && t.status === "InService" && (
                  <button onClick={() => post(path + "complete")}>
                    Complete
                  </button>
                )}
              </article>
            );
          })}
        <header>
          {page > 1 && (
            <button
              disabled={customer && ticketsLoading}
              onClick={() => setPage(page - 1)}
            >
              Previous
            </button>
          )}
          {tickets.length === 50 && (
            <button
              disabled={customer && ticketsLoading}
              onClick={() => setPage(page + 1)}
            >
              Next
            </button>
          )}
        </header>
      </fieldset>
    </>
  );
}

function lastBookingDate(today: string) {
  return new Date(Date.parse(today) + 15 * 86400000).toISOString().slice(0, 10);
}
