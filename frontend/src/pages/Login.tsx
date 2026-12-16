import { useState } from "react";
import type { FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import api, { errorMessage } from "../api/client";
import { saveSession } from "../api/session";

// Akun demo hanya tampil bila VITE_DEMO_LOGIN=true (lihat README). Nilai VITE_* ikut
// terbuka di bundle browser, jadi hanya isi VITE_DEMO_PASSWORD untuk demo publik.
const DEMO_ENABLED = import.meta.env.VITE_DEMO_LOGIN === "true";
const DEMO_PASSWORD: string = import.meta.env.VITE_DEMO_PASSWORD ?? "";
const DEMO_ACCOUNTS = [
  { username: "admin", label: "Admin" },
  { username: "supervisor", label: "Supervisor" },
  { username: "operator", label: "Operator" },
];

export default function Login() {
  const navigate = useNavigate();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function submit(e: FormEvent) {
    e.preventDefault();
    setLoading(true);
    setError("");
    try {
      const { data } = await api.post("/auth/login", { username, password });
      saveSession(data);
      navigate("/");
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="login">
      <form className="panel" onSubmit={submit}>
        <h1 className="h3 mb-1">PetroOps</h1>
        <p className="text-secondary">Daily well production reporting</p>
        {error && <div className="alert alert-danger py-2" role="alert">{error}</div>}
        <label className="form-label" htmlFor="username">Username</label>
        <input
          id="username"
          className="form-control mb-3"
          autoComplete="username"
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          required
        />
        <label className="form-label" htmlFor="password">Password</label>
        <input
          id="password"
          type="password"
          className="form-control mb-4"
          autoComplete="current-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          required
        />
        <button className="btn btn-primary w-100" disabled={loading}>
          {loading ? "Signing in…" : "Sign in"}
        </button>
        {DEMO_ENABLED && (
          <div className="demo-accounts">
            <p className="small mb-2">
              Demo accounts: click a role{DEMO_PASSWORD ? "" : ", then type the demo password"}.
            </p>
            <div className="d-flex flex-wrap gap-2">
              {DEMO_ACCOUNTS.map((a) => (
                <button
                  key={a.username}
                  type="button"
                  className="btn btn-sm btn-outline-secondary"
                  onClick={() => {
                    setUsername(a.username);
                    setPassword(DEMO_PASSWORD);
                    setError("");
                  }}
                >
                  {a.label}
                </button>
              ))}
            </div>
          </div>
        )}
      </form>
    </main>
  );
}
