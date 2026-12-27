import {
  ticketStatus,
  timingMs,
  queueChangedEvent,
  connectionState,
} from "../../config/constants";
import { routes, queueHubUrl } from "../../config/apiurl";
import { useEffect, useState } from "react";
import {
  HubConnectionBuilder,
  HttpTransportType,
  LogLevel,
} from "@microsoft/signalr";
import {
  request,
  formatMinutes,
  formatTime12h,
  type Ticket,
  type Session,
  type BreakTime,
} from "../../config/api";

type Tracking = {
  token: Ticket;
  organizationName: string;
  serviceName: string;
  counterName: string | null;
  position: number | null;
  customersAhead: number | null;
  approximateMinutes: number | null;
  estimatedStart: string | null;
  lastUpdatedUtc: string;
  notice: string | null;
  opens: string | null;
  closes: string | null;
  nextBreak: BreakTime | null;
  currentlyServing: { counter: string; displayToken: string; status: string }[];
};

export default function TicketTracking({
  session,
  id,
  stop,
  changed,
}: {
  session: Session;
  id: number;
  stop: () => void;
  changed: () => void;
}) {
  const [snapshot, setSnapshot] = useState<Tracking>();
  const [connection, setConnection] = useState<string>(
    connectionState.connecting,
  );
  const [error, setError] = useState("");
  useEffect(() => {
    let active = true,
      sequence = 0;
    let retry: ReturnType<typeof setTimeout>;
    const hub = new HubConnectionBuilder()
      .withUrl(queueHubUrl(), {
        accessTokenFactory: () => session.accessToken,
        transport: HttpTransportType.LongPolling,
      })
      .configureLogging(LogLevel.None)
      .withAutomaticReconnect()
      .build();
    async function update() {
      const current = ++sequence;
      try {
        const result = await request<Tracking>(routes.position(id), session);
        if (active && sequence === current) {
          setSnapshot(result);
          setError("");
        }
      } catch (e) {
        if (active && sequence === current) {
          setError((e as Error).message);
          setSnapshot(undefined);
        }
      }
    }
    function sync() {
      if (active) {
        setConnection(connectionState.live);
        void update();
        changed();
      }
    }
    function offline() {
      if (active) {
        setConnection(connectionState.polling);
        clearTimeout(retry);
        retry = setTimeout(connect, timingMs.reconnect);
      }
    }
    function connect() {
      if (active) hub.start().then(sync).catch(offline);
    }
    hub.on(queueChangedEvent, sync);
    hub.onreconnecting(() => {
      if (active) setConnection(connectionState.reconnecting);
    });
    hub.onreconnected(sync);
    hub.onclose(offline);
    connect();
    void update();
    const timer = setInterval(update, timingMs.trackingRefresh);
    window.addEventListener("online", update);
    return () => {
      active = false;
      clearTimeout(retry);
      clearInterval(timer);
      window.removeEventListener("online", update);
      void hub.stop();
    };
  }, [session, id, changed]);
  const t = snapshot?.token;
  return (
    <section className="live-ticket" aria-label="Ticket tracking">
      <article>
        <strong>{snapshot?.organizationName}</strong>
        <small>{error ? connectionState.offline : connection}</small>
      </article>
      {error ? (
        <p role="alert">{error}</p>
      ) : snapshot && t ? (
        <>
          <div role="status">
            <p>
              {snapshot.serviceName} · {t.bookingDate}{" "}
              {t.appointmentTime && formatTime12h(t.appointmentTime)}{" "}
              {t.providerName}
            </p>
            <h2>{t.displayToken}</h2>
            <strong>
              {t.status === ticketStatus.called
                ? "Your turn — proceed to " + snapshot.counterName
                : t.status}
            </strong>
            {t.status !== ticketStatus.called && snapshot.counterName && (
              <p>Assigned counter: {snapshot.counterName}</p>
            )}
            {snapshot.position !== null && (
              <div className="queue-numbers">
                <span>
                  Queue position<b>{snapshot.position}</b>
                </span>
                <span>
                  People ahead<b>{snapshot.customersAhead}</b>
                </span>
                <span>
                  Estimated wait
                  <b>
                    {snapshot.approximateMinutes === null
                      ? "Unavailable"
                      : snapshot.approximateMinutes === 0
                        ? "Ready soon"
                        : "~" + formatMinutes(snapshot.approximateMinutes)}
                  </b>
                </span>
              </div>
            )}
            {snapshot.estimatedStart && (
              <p>
                Expected service time: {formatTime12h(snapshot.estimatedStart)}{" "}
                · Times may change.
              </p>
            )}
            {snapshot.notice && <p>{snapshot.notice}</p>}
          </div>
          {snapshot.currentlyServing.map((c) => (
            <p key={c.counter + c.displayToken}>
              {c.status === ticketStatus.called
                ? ticketStatus.called
                : "Currently serving"}{" "}
              · {c.counter}: <b>{c.displayToken}</b>
            </p>
          ))}
          {snapshot.opens && snapshot.closes && (
            <p>
              Service hours: {formatTime12h(snapshot.opens)} –{" "}
              {formatTime12h(snapshot.closes)} (local)
            </p>
          )}
          {snapshot.nextBreak && (
            <p>
              Upcoming break ({snapshot.nextBreak.name}):{" "}
              {formatTime12h(snapshot.nextBreak.start)} –{" "}
              {formatTime12h(snapshot.nextBreak.end)}
            </p>
          )}
          <small>
            Last updated:{" "}
            {new Date(snapshot.lastUpdatedUtc).toLocaleTimeString()}
          </small>
        </>
      ) : (
        <p>Checking ticket…</p>
      )}
      <button className="link" onClick={stop}>
        Stop tracking
      </button>
    </section>
  );
}
