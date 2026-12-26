import { useState, useEffect } from "react";
import {
  request,
  type Session,
  type Service,
  type Ticket,
  type Counter,
} from "../../config/api";
import { usePermissions, type Permissions } from "../../hooks/usePermissions";
import ServiceEditor from "../services/ServiceEditor";

export default function Dashboard({ session }: { session: Session }) {
  const { permissions, error, retry } = usePermissions(session);
  if (error)
    return (
      <p role="alert">
        {error}
        <button onClick={retry}>Retry</button>
      </p>
    );
  if (!permissions) return <p>Loading permissions?</p>;
  if (!permissions.services.canRead) return <p>Access denied.</p>;
  return <QueueWorkspace session={session} permissions={permissions} />;
}

function QueueWorkspace({
  session,
  permissions,
}: {
  session: Session;
  permissions: Permissions;
}) {
  const [customer, setCustomer] = useState(!permissions.queue.canRead);
  const [counterId, setCounterId] = useState(0);
  const operate = !customer && permissions.queue.canUpdate;
  const [services, setServices] = useState<Service[]>([]);
  const [counters, setCounters] = useState<Counter[]>([]);
  const [tickets, setTickets] = useState<Ticket[]>([]);
  const [choice, select] = useState(0);
  const [date, setDate] = useState(() =>
    new Date().toLocaleDateString("sv-SE"),
  );
  const [page, setPage] = useState(1);
  const [revision, refresh] = useState(0);
  const [error, setError] = useState("");
  const [message, notify] = useState("");
  const [busy, setBusy] = useState(true);
  const counter = counters.find(
    (c) => c.counterId === counterId && c.serviceId === choice,
  );
  const serviceId = choice;

  useEffect(() => {
    let active = true;
    async function load() {
      setBusy(true);
      setError("");
      setTickets([]);
      const list = await request<Service[]>("services", session);
      if (!active) return;
      setServices(list);
      setCounters([]);
      const id = list.find((s) => s.serviceId === choice)?.serviceId;
      if (id && !customer && permissions.counters.canRead) {
        const desks = await request<Counter[]>(
          "services/" + id + "/counters",
          session,
        );
        if (!active) return;
        setCounters(desks);
      }
      const path = customer
        ? "tokens/me?page=" + page
        : id
          ? "services/" + id + "/queue?date=" + date + "&page=" + page
          : null;
      const rows = path ? await request<Ticket[]>(path, session) : [];
      if (active) setTickets(rows);
    }
    load()
      .catch((e) => {
        if (active) setError(e.message);
      })
      .finally(() => {
        if (active) setBusy(false);
      });
    return () => {
      active = false;
    };
  }, [session, choice, date, page, revision, permissions, customer]);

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
  function track(id: number) {
    return run(async () => {
      const t = await request<{
        token: Ticket;
        position: number | null;
        customersAhead: number | null;
        approximateMinutes: number | null;
      }>("tokens/" + id + "/position", session);
      return (
        "Token #" +
        t.token.tokenNumber +
        " · " +
        t.token.status +
        (t.position != null
          ? " · Position " + t.position + " · " + t.customersAhead + " ahead"
          : "") +
        (t.approximateMinutes != null
          ? " · About " + Math.ceil(t.approximateMinutes) + " min"
          : "")
      );
    });
  }
  return (
    <>
      <p>{session.role} dashboard</p>
      {permissions.queue.canRead && permissions.bookings.canRead && (
        <button
          className="link"
          disabled={busy}
          onClick={() => {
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
      <h2>{customer ? "Book a token" : "Service queue"}</h2>
      <fieldset disabled={busy}>
        <article>
          <select
            aria-label="Service"
            value={choice}
            onChange={(e) => {
              select(Number(e.target.value));
              setCounterId(0);
              setPage(1);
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
          {operate && choice !== 0 && (
            <select
              aria-label="Counter"
              value={counter?.counterId ?? 0}
              onChange={(e) => setCounterId(Number(e.target.value))}
            >
              <option value={0}>Choose a counter</option>
              {counters
                .filter((c) => c.isActive)
                .map((c) => (
                  <option key={c.counterId} value={c.counterId}>
                    {c.name}
                  </option>
                ))}
            </select>
          )}
          <input
            aria-label="Queue date"
            type="date"
            value={date}
            onChange={(e) => {
              setDate(e.target.value);
              setPage(1);
              notify("");
            }}
          />
          {customer && permissions.bookings.canWrite && (
            <button
              disabled={!serviceId || !date}
              onClick={() => post("tokens", { serviceId, bookingDate: date })}
            >
              Book token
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
        {!customer &&
          (permissions.services.canWrite ||
            permissions.services.canUpdate ||
            permissions.services.canDelete) && (
            <ServiceEditor
              key={choice}
              session={session}
              service={services.find((s) => s.serviceId === choice)}
              access={permissions.services}
              saved={(id) => {
                select(id);
                setCounterId(0);
                setPage(1);
                refresh((n) => n + 1);
              }}
            />
          )}
        {error && <p role="alert">{error}</p>}
        <p role="status">{busy ? "Loading…" : message}</p>
        <header>
          <h3>{customer ? "My tokens" : "Tokens"}</h3>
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
        {!busy && !error && !tickets.length && (
          <p>
            {customer || choice
              ? "No tokens on this page."
              : "Make a selection to see the queue."}
          </p>
        )}
        {tickets.map((t) => {
          const path = "tokens/" + t.tokenId + "/";
          const assigned = operate && counter?.currentTokenId === t.tokenId;
          return (
            <article key={t.tokenId}>
              <strong>#{t.tokenNumber}</strong>
              <div>
                {services.find((s) => s.serviceId === t.serviceId)?.name}
                <br />
                <small>{t.bookingDate}</small>
              </div>
              <b>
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
            <button onClick={() => setPage(page - 1)}>Previous</button>
          )}
          {tickets.length === 50 && (
            <button onClick={() => setPage(page + 1)}>Next</button>
          )}
        </header>
      </fieldset>
    </>
  );
}
