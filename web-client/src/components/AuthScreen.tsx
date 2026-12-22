import { useState, type FormEvent } from "react";
import { Shield, LogIn, UserPlus } from "lucide-react";
import { api, ApiError, setTokens } from "../api/client";
import type { UserProfileDto } from "../api/types";

interface Props {
  onAuthenticated: (user: UserProfileDto) => void;
}

export function AuthScreen({ onAuthenticated }: Props) {
  const [mode, setMode] = useState<"login" | "register">("login");
  const [username, setUsername] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      const res =
        mode === "login"
          ? await api.login(username.trim(), password)
          : await api.register(username.trim(), email.trim(), password);
      setTokens(res.accessToken, res.refreshToken);
      onAuthenticated(res.user);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Unable to reach game server.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="screen-center">
      <form className="panel-ornate auth-card" onSubmit={handleSubmit}>
        <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
          <Shield size={24} color="var(--text-gold)" />
          <div>
            <h1 className="auth-title">Ashwalker Online</h1>
            <div className="muted" style={{ fontSize: 12 }}>
              Server-Authoritative Action RPG
            </div>
          </div>
        </div>

        <div className="tab-row" role="tablist">
          <button
            type="button"
            role="tab"
            aria-selected={mode === "login"}
            className={`tab-btn ${mode === "login" ? "active" : ""}`}
            onClick={() => {
              setMode("login");
              setError(null);
            }}
          >
            Sign In
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={mode === "register"}
            className={`tab-btn ${mode === "register" ? "active" : ""}`}
            onClick={() => {
              setMode("register");
              setError(null);
            }}
          >
            Register
          </button>
        </div>

        <div>
          <label className="field-label" htmlFor="auth-user">
            {mode === "login" ? "Username or Email" : "Username (3-24 chars)"}
          </label>
          <input
            id="auth-user"
            className="input"
            type="text"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            required
            autoComplete="username"
          />
        </div>

        {mode === "register" && (
          <div>
            <label className="field-label" htmlFor="auth-email">
              Email Address
            </label>
            <input
              id="auth-email"
              className="input"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
              autoComplete="email"
            />
          </div>
        )}

        <div>
          <label className="field-label" htmlFor="auth-pass">
            Password {mode === "register" ? "(min 8 chars)" : ""}
          </label>
          <input
            id="auth-pass"
            className="input"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            minLength={mode === "register" ? 8 : 1}
            autoComplete={mode === "login" ? "current-password" : "new-password"}
          />
        </div>

        {error && (
          <div className="error-banner" role="alert">
            {error}
          </div>
        )}

        <button className="btn btn-primary" type="submit" disabled={busy}>
          {mode === "login" ? <LogIn size={16} /> : <UserPlus size={16} />}
          {busy ? "Authenticating..." : mode === "login" ? "Enter Realm" : "Create Account"}
        </button>
      </form>
    </div>
  );
}
