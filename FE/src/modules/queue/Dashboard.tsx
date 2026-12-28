import {
  roles,
  sections,
  type Section,
  ticketStatus,
  statusOptions,
  cancellableStatuses,
  clock,
  defaults,
  limits,
  timingMs,
  messages,
} from "../../config/constants";
import { routes } from "../../config/apiurl";
import OrganizationSettings from "../admin/OrganizationSettings";
import TicketTracking from "./TicketTracking";
import { saveHours } from "../services/HoursEditor";
import { useState, useEffect, useCallback } from "react";
import {
  request,
  formatMinutes,
  formatTime12h,
  type Session,
  type Service,
  type Ticket,
  type QueueTicket,
  type Counter,
  type Holiday,
  type ProviderCatalog,
} from "../../config/api";
import { usePermissions, type Permissions } from "../../hooks/usePermissions";
import Management from "../admin/Management";

export default function Dashboard({ session }: { session: Session }) {
  const [tab, setTab] = useState<Section>(sections.queue);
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
  const tabs: Section[] = [sections.queue];
  if (session.role === roles.admin) tabs.push(sections.organization);
  if (permissions.services.canWrite || permissions.services.canUpdate)
    tabs.push(sections.services);
  if (permissions.counters.canRead && permissions.counters.canWrite)
    tabs.push(sections.counters);
  if (permissions.staff.canRead && permissions.counters.canRead)
    tabs.push(sections.staff);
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
      {tab === sections.organization && session.role === roles.admin ? (
        <OrganizationSettings session={session} />
      ) : tab === sections.queue || !tabs.includes(tab) ? (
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
  const [catalogInfo, setCatalogInfo] = useState<ProviderCatalog | null>(null);
  const [holidays, setHolidays] = useState<Holiday[]>([]);
  const [time, setTime] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [report, setReport] = useState<{
    totalIssued: number;
    counts: Record<string, number>;
  }>();
  const [today, setToday] = useState("");
  const [lastDate, setLastDate] = useState("");
  const [counterId, setCounterId] = useState(0);
  const operate = !customer && permissions.queue.canUpdate;
  const [services, setServices] = useState<Service[]>([]);
  const [counters, setCounters] = useState<Counter[]>([]);
  const [tickets, setTickets] = useState<(Ticket | QueueTicket)[]>([]);
  const [choice, select] = useState(0);
  const [date, setDate] = useState(() => (customer ? "" : today));
  const [page, setPage] = useState<number>(defaults.firstPage);
  const [revision, refresh] = useState(0);
  const [error, setError] = useState("");
  const [message, notify] = useState("");
  const [busy, setBusy] = useState(false);
  const [catalogLoading, setCatalogLoading] = useState(true);
  const [catalogError, setCatalogError] = useState("");
  const [ticketsLoading, setTicketsLoading] = useState(false);
  const [ticketsError, setTicketsError] = useState("");
  const queuePage = customer ? defaults.firstPage : page;
  const counter = counters.find(
    (c) => c.counterId === counterId && c.serviceId === choice,
  );
  const serviceId = choice;

  useEffect(() => {
    if (!customer) return;
    let active = true;
    setTicketsLoading(true);
    setTicketsError("");
    request<Ticket[]>(routes.myTokens(page), session)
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
      setCatalogInfo(null);
      setCounters([]);
      if (!customer) setTickets([]);
      const list = await request<Service[]>(routes.services, session);
      if (!active) return;
      setServices(list);
      const id = list.find((s) => s.serviceId === choice)?.serviceId;
      const bookingWindow = await request<{
        today: string;
        lastDate: string;
        holidays?: Holiday[];
      }>(routes.bookingWindow, session);
      if (!active) return;
      setToday(bookingWindow.today);
      setLastDate(bookingWindow.lastDate);
      setHolidays(bookingWindow.holidays ?? []);
      if (
        !date ||
        (date === today && today !== bookingWindow.today) ||
        (customer &&
          (date < bookingWindow.today || date > bookingWindow.lastDate))
      ) {
        setTime("");
        setDate(bookingWindow.today);
        return;
      }
      if (customer) {
        if (!id) return;
        const catalog = await request<ProviderCatalog>(
          routes.providers(id, date),
          session,
        );
        if (!active) return;
        setCatalogInfo(catalog);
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
          routes.serviceCounters(id),
          session,
        );
        if (!active) return;
        setCounters(desks);
      }
      const path = id ? routes.queue(id, date, queuePage) : null;
      const rows = path ? await request<QueueTicket[]>(path, session) : [];
      if (active) setTickets(rows);
      if (permissions.reports.canRead && date) {
        const summary = await request<{
          totalIssued: number;
          counts: Record<string, number>;
        }>(routes.dailyReport(date, id), session);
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
  }, [
    session,
    choice,
    date,
    queuePage,
    revision,
    permissions,
    customer,
    today,
  ]);

  useEffect(() => {
    if (!customer || catalogLoading || catalogError || !counterId) return;
    if (!counter) {
      setCounterId(0);
    }
    if (time && !counter?.slots?.includes(time)) {
      setTime("");
    }
  }, [customer, catalogLoading, catalogError, counterId, counter, time]);

  useEffect(() => {
    if (busy || (!customer && !choice)) return;
    const timer = setInterval(() => {
      if (
        !document.hidden &&
        !document.activeElement?.matches("input,select,textarea")
      )
        refresh((n) => n + 1);
    }, timingMs.dashboardRefresh);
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
      setPage(defaults.firstPage);
      refresh((n) => n + 1);
      if (customer && path === routes.tokens) track(ticket.tokenId);
      return "Token #" + ticket.displayToken + " · " + ticket.status;
    });
  }
  const [tracked, track] = useState<number>();
  const changed = useCallback(() => refresh((n) => n + 1), []);
  return (
    <>
      <p className="eyebrow">
        {customer
          ? "Customer portal"
          : session.role === roles.staff
            ? "Staff portal"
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
            setPage(defaults.firstPage);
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
              if (!customer) setPage(defaults.firstPage);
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
                  {slot.slice(0, clock.timeLength)}
                </option>
              ))}
            </select>
          )}
          <input
            max={customer ? lastDate : undefined}
            min={customer ? today : undefined}
            aria-label="Queue date"
            type="date"
            value={date}
            onChange={(e) => {
              setTime("");
              setDate(e.target.value);
              if (!customer) setPage(defaults.firstPage);
              notify("");
            }}
          />
          {customer && permissions.bookings.canWrite && (
            <button
              disabled={
                !catalogInfo?.isOpen ||
                !remaining ||
                !serviceId ||
                !date ||
                (!!counter && !counter.slots?.includes(time))
              }
              onClick={() =>
                post(routes.tokens, {
                  serviceId,
                  bookingDate: date,
                  ...(counter
                    ? { providerId: counter.counterId, appointmentTime: time }
                    : {}),
                })
              }
            >
              Book token
            </button>
          )}
          {operate && counter && (
            <button
              type="button"
              disabled={!!counter.currentTokenId}
              onClick={() =>
                run(async () => {
                  await saveHours(session, {
                    ...counter,
                    offline: !counter.offline,
                  });
                  changed();
                  return counter.offline ? "Counter online" : "Counter offline";
                })
              }
            >
              {counter.offline ? "Go online" : "Take offline"}
            </button>
          )}
          {operate && permissions.queue.canWrite && (
            <button
              disabled={
                !counter ||
                counter.offline ||
                !!counter.currentTokenId ||
                date !== today
              }
              onClick={() => post(routes.callNext(counterId))}
            >
              Call next
            </button>
          )}
        </article>
        {customer &&
          !catalogLoading &&
          (() => {
            const matchedHoliday = holidays.find((h) => h.date === date);
            return matchedHoliday ? (
              <p className="holiday-banner" role="status">
                Holiday on {date}: <strong>{matchedHoliday.name}</strong> —
                booking is closed on this date.
              </p>
            ) : null;
          })()}
        {customer &&
          choice !== 0 &&
          !catalogLoading &&
          !catalogError &&
          catalogInfo && (
            <section
              className="availability-card"
              aria-label="Service availability"
            >
              <h4>
                {services.find((s) => s.serviceId === choice)?.name ??
                  "Selected service"}
              </h4>
              {!catalogInfo.isOpen || catalogInfo.remaining === 0 ? (
                <p role="status">
                  {catalogInfo.reason ??
                    "Closed or fully booked for this date."}
                </p>
              ) : (
                <div className="info-rows">
                  {catalogInfo.opens && catalogInfo.closes && (
                    <div>
                      <span>Working hours</span>
                      <strong>
                        {formatTime12h(catalogInfo.opens)} –{" "}
                        {formatTime12h(catalogInfo.closes)}
                      </strong>
                    </div>
                  )}
                  <div>
                    <span>Average service time</span>
                    <strong>{formatMinutes(catalogInfo.averageMinutes)}</strong>
                  </div>
                  {date === today && (
                    <div>
                      <span>People waiting</span>
                      <strong>{catalogInfo.waitingCount}</strong>
                    </div>
                  )}
                  <div>
                    <span>Available counters</span>
                    <strong>{catalogInfo.availableCounters}</strong>
                  </div>
                  {date === today && (
                    <div>
                      <span>Estimated wait</span>
                      <strong>
                        {catalogInfo.estimatedWaitMinutes === null
                          ? "Unavailable"
                          : catalogInfo.estimatedWaitMinutes === 0
                            ? "Ready soon"
                            : "~" +
                              formatMinutes(catalogInfo.estimatedWaitMinutes)}
                      </strong>
                    </div>
                  )}
                  {catalogInfo.nextBreak && (
                    <div>
                      <span>Next break</span>
                      <strong>
                        {formatTime12h(catalogInfo.nextBreak.start)} –{" "}
                        {formatTime12h(catalogInfo.nextBreak.end)}
                      </strong>
                    </div>
                  )}
                  <div>
                    <span>Remaining tokens</span>
                    <strong>{catalogInfo.remaining}</strong>
                  </div>
                </div>
              )}
            </section>
          )}
        {customer && holidays.length > 0 && choice === 0 && (
          <small className="field-hint">
            Upcoming holidays:{" "}
            {holidays.map((h) => `${h.name} (${h.date})`).join(", ")}
          </small>
        )}
        {catalogError && <p role="alert">{catalogError}</p>}
        {catalogLoading && <p role="status">Loading services...</p>}
      </fieldset>
      <fieldset disabled={busy || (!customer && catalogLoading)}>
        {customer && tracked && (
          <TicketTracking
            key={tracked}
            id={tracked}
            session={session}
            changed={changed}
            stop={() => track(undefined)}
          />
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
            placeholder={customer ? "Search this page" : "Search name, email or token on this page"}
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
            {statusOptions.map((s) => (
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
                t.displayToken,
                !customer && "customerName" in t ? t.customerName : "",
                !customer && "customerEmail" in t ? t.customerEmail : "",
                t.providerName,
                t.bookingDate,
                t.serviceName ??
                  services.find((s) => s.serviceId === t.serviceId)?.name,
              ]
                .join(" ")
                .toLowerCase()
                .includes(search.trim().toLowerCase()),
          )
          .map((t) => {
            const assigned = operate && counter?.currentTokenId === t.tokenId;
            return (
              <article key={t.tokenId}>
                <strong>#{t.displayToken}</strong>
                {!customer && permissions.queue.canRead && "customerName" in t && (
                  <div className="queue-customer">
                    <strong>{t.customerName}</strong>
                    <small>{t.customerEmail}</small>
                  </div>
                )}
                <div>
                  {t.serviceName ??
                    services.find((s) => s.serviceId === t.serviceId)?.name}
                  <br />
                  <small>
                    {t.bookingDate}{" "}
                    {t.appointmentTime?.slice(0, clock.timeLength)}{" "}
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
                  cancellableStatuses.includes(t.status) && (
                    <button
                      className="link"
                      onClick={() => {
                        if (!customer) {
                          const reason = prompt(messages.cancelReason);
                          if (reason?.trim())
                            post(routes.cancel(t.tokenId), { reason });
                          return;
                        }
                        if (
                          confirm(messages.confirmCancellation(t.displayToken))
                        )
                          post(routes.cancel(t.tokenId));
                      }}
                    >
                      Cancel
                    </button>
                  )}
                {assigned && t.status === ticketStatus.called && (
                  <>
                    <button onClick={() => post(routes.start(t.tokenId))}>
                      Start
                    </button>
                    <button
                      className="link"
                      onClick={() => {
                        const reason = prompt(messages.skipReason);
                        if (reason?.trim())
                          post(routes.skip(t.tokenId), { reason });
                      }}
                    >
                      Skip
                    </button>
                  </>
                )}
                {assigned && t.status === ticketStatus.inService && (
                  <button onClick={() => post(routes.complete(t.tokenId))}>
                    Complete
                  </button>
                )}
              </article>
            );
          })}
        <header>
          {page > defaults.firstPage && (
            <button
              disabled={customer && ticketsLoading}
              onClick={() => setPage(page - 1)}
            >
              Previous
            </button>
          )}
          {tickets.length === limits.pageSize && (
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
