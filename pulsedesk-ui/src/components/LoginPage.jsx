import { useState } from "react";
import { authApi } from "../api/ticketApi";

export default function LoginPage({ onLoginSuccess }) {
  const [isRegister, setIsRegister] = useState(false);
  const [form, setForm] = useState({
    employeeCode: "",
    fullName: "",
    email: "",
    identifier: "",
    password: "",
  });
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    setSubmitting(true);
    try {
      const data = isRegister
        ? await authApi.register({
            fullName: form.fullName,
            email: form.email,
            password: form.password,
            employeeCode: form.employeeCode.trim() || null,
          })
        : await authApi.login({
            identifier: form.identifier,
            password: form.password,
          });
      onLoginSuccess(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="auth-wrapper">
      <div className="card auth-card">
        <h1>PulseDesk</h1>
        <p className="auth-subtitle">
          {isRegister ? "Create an Employee Account" : "Sign in to Incident & SLA Portal"}
        </p>

        {error && <div className="alert-banner">{error}</div>}

        <form className="form-grid" onSubmit={handleSubmit}>
          {isRegister ? (
            <>
              <input
                type="text"
                placeholder="Custom User ID (optional, e.g. EMP-101)"
                value={form.employeeCode}
                onChange={(e) => setForm({ ...form, employeeCode: e.target.value })}
                maxLength={30}
              />
              <input
                type="text"
                placeholder="Full name"
                value={form.fullName}
                onChange={(e) => setForm({ ...form, fullName: e.target.value })}
                required
                minLength={2}
              />
              <input
                type="email"
                placeholder="Email address"
                value={form.email}
                onChange={(e) => setForm({ ...form, email: e.target.value })}
                required
              />
            </>
          ) : (
            <input
              type="text"
              placeholder="Email or User ID (e.g. ADM-001)"
              value={form.identifier}
              onChange={(e) => setForm({ ...form, identifier: e.target.value })}
              required
            />
          )}

          <input
            type="password"
            placeholder="Password (min 6 chars)"
            value={form.password}
            onChange={(e) => setForm({ ...form, password: e.target.value })}
            required
            minLength={6}
          />

          <button type="submit" disabled={submitting}>
            {submitting ? "Please wait..." : isRegister ? "Register as User" : "Sign In"}
          </button>
        </form>

        <button
          type="button"
          className="btn-link"
          onClick={() => {
            setIsRegister(!isRegister);
            setError("");
          }}
        >
          {isRegister
            ? "Already have an account? Sign In"
            : "Need an employee account? Register"}
        </button>

        <p className="auth-footnote">
          Engineer and Admin accounts are provisioned by an Administrator inside Manage Users.
        </p>
      </div>
    </div>
  );
}