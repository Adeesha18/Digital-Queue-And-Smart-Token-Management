import {
  roles,
  signInOptions,
  defaults,
  limits,
  organizationSavedEvent,
  messages,
} from "./config/constants";
import { routes } from "./config/apiurl";
import { useEffect, useState, type FormEvent } from "react";
import { createRoot } from "react-dom/client";
import {
  ArrowRight,
  Ticket,
  Mail,
  LockKeyhole,
  Eye,
  EyeOff,
  UserRound,
  Sparkle,
} from "lucide-react";
import { request, type Session } from "./config/api";
import Dashboard from "./modules/queue/Dashboard";
import "./style.css";

function App() {
  const [session, setSession] = useState<Session>();
  const [organization, setOrganization] = useState<string>(defaults.appName);
  useEffect(() => {
    let active = true;
    const load = () =>
      request<{ name: string }>(routes.organization)
        .then((o) => {
          if (active) setOrganization(o.name);
        })
        .catch(() => {});
    load();
    window.addEventListener(organizationSavedEvent, load);
    return () => {
      active = false;
      window.removeEventListener(organizationSavedEvent, load);
    };
  }, []);
  const [provider, setProvider] = useState(false);
  const [signup, setSignup] = useState(false);
  const [visible, show] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    const credentials = {
      email: String(fields.get("email")).trim(),
      password: fields.get("password"),
    };
    setBusy(true);
    setError("");
    try {
      if (signup) {
        await request(routes.register, undefined, {
          ...credentials,
          name: fields.get("name"),
        });
        setSignup(false);
      }
      const account = await request<Session>(
        routes.login,
        undefined,
        credentials,
      );
      if (provider && account.role === roles.customer)
        throw new Error(messages.customerSignIn);
      setSession(account);
      show(false);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  const brand = (
    <strong className="brand">
      <i>
        <Ticket />
      </i>
      {organization}
    </strong>
  );
  if (session)
    return (
      <main>
        <header>
          {brand}
          <div className="account-actions">
            <button className="link" onClick={() => setSession(undefined)}>
              Sign out
            </button>
            <button className="profile-trigger" popoverTarget="profile">
              <UserRound size={18} aria-hidden="true" />
              Profile
            </button>
            <div id="profile" popover="auto" role="region" aria-label="My profile">
              <span className="eyebrow">My profile</span>
              <strong>{session.name}</strong>
              <span>{session.email}</span>
            </div>
          </div>
        </header>
        <Dashboard session={session} />
      </main>
    );
  return (
    <div className="split">
      <aside>
        {brand}
        <div className="hero">
          <h1>
            Skip the line.
            <br />
            <em>Keep your time.</em>
          </h1>
          <p>
            Book a token and track your place in the queue
            <br className="wide" /> from wherever you are.
          </p>
          <div className="art" aria-hidden="true">
            <Sparkle className="star" />
            <Sparkle className="small" />
            <div className="paper">
              <div>
                <b>QUEUE TOKEN</b>
                <strong>A-042</strong>
              </div>
              <span />
            </div>
          </div>
        </div>
      </aside>
      <section>
        <form onSubmit={submit}>
          <nav className="portal" aria-label="Sign in portal">
            {signInOptions.map((name, i) => (
              <button
                key={name}
                type="button"
                disabled={busy}
                aria-pressed={provider === !!i}
                onClick={() => {
                  setProvider(!!i);
                  setSignup(false);
                  setError("");
                  show(false);
                }}
              >
                {name}
              </button>
            ))}
          </nav>
          <h2>
            {provider
              ? "Staff sign in"
              : signup
                ? "Create account"
                : "Welcome back"}
          </h2>
          <p>
            {signup
              ? "Register to book your first token."
              : "Sign in to your Digital Queue account."}
          </p>
          {signup && (
            <label>
              Full name
              <div>
                <UserRound />
                <input
                  name="name"
                  required
                  maxLength={limits.name}
                  placeholder="Your full name"
                />
              </div>
            </label>
          )}
          <label>
            Email address
            <div>
              <Mail />
              <input
                type="email"
                name="email"
                autoComplete="email"
                required
                placeholder="you@example.com"
              />
            </div>
          </label>
          <label>
            Password
            <div>
              <LockKeyhole />
              <input
                name="password"
                required
                type={visible ? "text" : "password"}
                autoComplete={signup ? "new-password" : "current-password"}
                minLength={signup ? limits.passwordMin : 1}
                maxLength={limits.passwordMax}
                placeholder={
                  signup
                    ? `At least ${limits.passwordMin} characters`
                    : "Enter your password"
                }
              />
              <button
                type="button"
                className="link"
                aria-label={visible ? "Hide password" : "Show password"}
                onClick={() => show(!visible)}
              >
                {visible ? <EyeOff /> : <Eye />}
              </button>
            </div>
          </label>
          {error && <p role="alert">{error}</p>}
          <button disabled={busy}>
            {busy ? "Please wait…" : signup ? "Create account" : "Sign in"}
            <ArrowRight />
          </button>
          {!provider && (
            <footer>
              {signup ? "Already have an account?" : "Don’t have an account?"}{" "}
              <button
                disabled={busy}
                type="button"
                className="link"
                onClick={() => {
                  setSignup(!signup);
                  setError("");
                  show(false);
                }}
              >
                {signup ? "Sign in" : "Create account"}
              </button>
            </footer>
          )}
        </form>
      </section>
    </div>
  );
}
createRoot(document.getElementById("root")!).render(<App />);
