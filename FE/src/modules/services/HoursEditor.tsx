import {
  clock,
  limits,
  connectionState,
  methods,
} from "../../config/constants";
import { routes } from "../../config/apiurl";
import { useState } from "react";
import {
  request,
  type Session,
  type Counter,
  type BreakTime,
} from "../../config/api";

export function HoursEditor({
  value,
  change,
  optional = false,
  allowBreaks = true,
  hoursDisabled = false,
}: {
  value: { opens: string | null; closes: string | null; breaks: BreakTime[] };
  change: (patch: {
    opens?: string;
    closes?: string;
    breaks?: BreakTime[];
  }) => void;
  optional?: boolean;
  allowBreaks?: boolean;
  hoursDisabled?: boolean;
}) {
  const { breaks } = value;
  return (
    <>
      <div className="form-grid">
        {(["opens", "closes"] as const).map((key) => (
          <label key={key}>
            {key === "opens" ? "Opening time" : "Closing time"}
            <input
              type="time"
              required={!optional && !hoursDisabled}
              disabled={hoursDisabled}
              value={value[key] ? value[key]!.slice(0, clock.timeLength) : ""}
              onChange={(e) => change({ [key]: e.target.value })}
            />
          </label>
        ))}
      </div>
      {allowBreaks && (
        <>
          {breaks.map((pause, index) => (
            <div className="break-row" key={index}>
              {(["name", "start", "end"] as const).map((key) => (
                <label key={key}>
                  Break {key}
                  <input
                    type={key === "name" ? "text" : "time"}
                    required
                    maxLength={limits.breakName}
                    value={
                      key === "name"
                        ? pause[key]
                        : pause[key].slice(0, clock.timeLength)
                    }
                    onChange={(e) =>
                      change({
                        breaks: breaks.map((b, i) =>
                          i === index ? { ...b, [key]: e.target.value } : b,
                        ),
                      })
                    }
                  />
                </label>
              ))}
              <button
                className="link"
                type="button"
                onClick={() =>
                  change({ breaks: breaks.filter((_, i) => i !== index) })
                }
              >
                Remove
              </button>
            </div>
          ))}
          <button
            type="button"
            className="link"
            onClick={() =>
              change({ breaks: [...breaks, { name: "", start: "", end: "" }] })
            }
          >
            + Add break
          </button>
        </>
      )}
    </>
  );
}

export function saveHours(session: Session, c: Counter) {
  const { offline, opens, closes, breaks, version } = c;
  return request<Counter>(
    routes.counterAvailability(c.counterId),
    session,
    { offline, opens: opens || null, closes: closes || null, breaks, version },
    methods.patch,
  );
}

export function CounterEditor({
  session,
  counter,
  saved,
}: {
  session: Session;
  counter: Counter;
  saved: () => void;
}) {
  const [draft, setDraft] = useState(counter);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  return (
    <details className="configuration">
      <summary>
        {counter.offline ? connectionState.offline : "Online"} · Counter hours
      </summary>
      <fieldset disabled={busy}>
        <label>
          <input
            type="checkbox"
            checked={draft.offline}
            onChange={(e) => setDraft({ ...draft, offline: e.target.checked })}
          />{" "}
          Temporarily offline
        </label>
        <p>
          Leave times blank to inherit service hours. Counter breaks are
          additional.
        </p>
        <HoursEditor
          optional
          value={draft}
          change={(patch) => setDraft({ ...draft, ...patch })}
        />
        <button
          type="button"
          onClick={async () => {
            setBusy(true);
            try {
              await saveHours(session, draft);
              saved();
            } catch (e) {
              setError((e as Error).message);
            } finally {
              setBusy(false);
            }
          }}
        >
          Save counter hours
        </button>
        {error && <p role="alert">{error}</p>}
      </fieldset>
    </details>
  );
}
