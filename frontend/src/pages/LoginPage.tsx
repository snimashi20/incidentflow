// The login form. Notice this component doesn't talk to the API directly - it
// calls `login()` from AuthContext, which handles the actual request and
// updates the shared "who is logged in" state that the rest of the app reads.
import { FormEvent, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { ApiError } from "../api/client";
import { AuthLayout } from "../components/AuthLayout";
import { Brand } from "../components/Brand";
import { IconAlert } from "../components/Icons";

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate(); // lets us redirect the browser after a successful login
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false); // disables the button while the request is in flight

  async function handleSubmit(e: FormEvent) {
    e.preventDefault(); // stop the browser from doing a full page reload on form submit
    setError(null);
    setSubmitting(true);
    try {
      await login(email, password);
      navigate("/incidents");
    } catch (err) {
      // ApiError carries the backend's actual error message (e.g. "Invalid
      // email or password"); anything else falls back to a generic message.
      setError(err instanceof ApiError ? err.message : "Login failed");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AuthLayout>
      <form className="auth-card card" onSubmit={handleSubmit}>
        {/* The logo only appears here on narrow screens, where AuthLayout's
            branded left panel is hidden - see .auth-aside in index.css. */}
        <div className="auth-brand-inline">
          <Brand />
        </div>

        <div className="auth-card-head">
          <h1>Welcome back</h1>
          <p className="muted">Sign in to pick up the incident board.</p>
        </div>

        {error && (
          <div className="error-banner">
            <IconAlert size={15} />
            <span>{error}</span>
          </div>
        )}

        <label>
          Email
          <input
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="you@company.com"
            autoComplete="email"
            required
          />
        </label>
        <label>
          Password
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder="••••••••"
            // Tells the browser's password manager this is an existing login
            // rather than a new sign-up, so it offers to fill it in.
            autoComplete="current-password"
            required
          />
        </label>

        <button type="submit" className="block" disabled={submitting}>
          {submitting ? "Signing in..." : "Sign in"}
        </button>

        <p className="auth-foot">
          No account? <Link to="/register">Create one</Link>
        </p>
      </form>
    </AuthLayout>
  );
}
