import { useEffect, useRef, useState } from "react";
import { userApi } from "../api/ticketApi";
import CustomSelect from "./CustomSelect";

const ROLE_OPTIONS = [
  { value: "User", label: "User", sublabel: "Raises & closes own tickets" },
  { value: "Engineer", label: "Engineer", sublabel: "Resolves assigned tickets" },
  { value: "Admin", label: "Admin", sublabel: "Full assignment & user control" },
];

const ROLE_FILTER_OPTIONS = [
  { value: "", label: "All Roles" },
  { value: "Admin", label: "Admin" },
  { value: "Engineer", label: "Engineer" },
  { value: "User", label: "User" },
];

const INITIAL_USER_FORM = {
  employeeCode: "",
  fullName: "",
  email: "",
  password: "",
  role: "Engineer",
};

export default function UserManagementPanel({
  currentUserId,
  onUsersChanged,
  onNotify,
}) {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [filters, setFilters] = useState({ role: "", search: "" });
  const [form, setForm] = useState(INITIAL_USER_FORM);
  const [submitting, setSubmitting] = useState(false);

  const onNotifyRef = useRef(onNotify);
  const onUsersChangedRef = useRef(onUsersChanged);

  useEffect(() => {
    onNotifyRef.current = onNotify;
    onUsersChangedRef.current = onUsersChanged;
  }, [onNotify, onUsersChanged]);

  useEffect(() => {
    let active = true;

    const timer = setTimeout(async () => {
      try {
        const data = await userApi.getAll(filters);
        if (active) setUsers(data);
      } catch (err) {
        if (active) onNotifyRef.current("error", "Failed to Load Users", err.message);
      } finally {
        if (active) setLoading(false);
      }
    }, 200);

    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [filters]);

  const handleCreateUser = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      const created = await userApi.create({
        employeeCode: form.employeeCode.trim() || null,
        fullName: form.fullName,
        email: form.email,
        password: form.password,
        role: form.role,
      });
      setUsers((prev) => [created, ...prev]);
      setForm(INITIAL_USER_FORM);
      onUsersChangedRef.current();
      onNotifyRef.current(
        "success",
        "Account Created",
        `${created.fullName} (${created.employeeCode}) added as ${created.role}.`
      );
    } catch (err) {
      onNotifyRef.current("error", "Creation Failed", err.message);
    } finally {
      setSubmitting(false);
    }
  };

  const handleRoleChange = async (user, newRole) => {
    if (user.role === newRole) return;
    try {
      const updated = await userApi.updateRole(user.id, newRole);
      setUsers((prev) => prev.map((u) => (u.id === updated.id ? updated : u)));
      onUsersChangedRef.current();
      onNotifyRef.current(
        "success",
        "Role Updated",
        `${updated.employeeCode} is now ${updated.role}.`
      );
    } catch (err) {
      onNotifyRef.current("error", "Role Update Failed", err.message);
    }
  };

  const handleStatusToggle = async (user) => {
    try {
      const updated = await userApi.updateStatus(user.id, !user.isActive);
      setUsers((prev) => prev.map((u) => (u.id === updated.id ? updated : u)));
      onUsersChangedRef.current();
      onNotifyRef.current(
        updated.isActive ? "success" : "warning",
        updated.isActive ? "Account Reactivated" : "Account Deactivated",
        `${updated.fullName} (${updated.employeeCode}).`
      );
    } catch (err) {
      onNotifyRef.current("error", "Status Update Failed", err.message);
    }
  };

  return (
    <div className="user-mgmt-grid">
      <form className="card form-grid" onSubmit={handleCreateUser}>
        <h2>Create User / Engineer / Admin Account</h2>

        <div className="form-row">
          <input
            type="text"
            placeholder="Custom ID (optional, e.g. ENG-101)"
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
        </div>

        <div className="form-row">
          <input
            type="email"
            placeholder="Email address"
            value={form.email}
            onChange={(e) => setForm({ ...form, email: e.target.value })}
            required
          />
          <input
            type="password"
            placeholder="Initial password (min 6 chars)"
            value={form.password}
            onChange={(e) => setForm({ ...form, password: e.target.value })}
            required
            minLength={6}
          />
        </div>

        <div className="form-row">
          <CustomSelect
            options={ROLE_OPTIONS}
            value={form.role}
            onChange={(val) => setForm({ ...form, role: val })}
            placeholder="Select Role"
          />
          <button type="submit" disabled={submitting}>
            {submitting ? "Creating..." : "Create Account"}
          </button>
        </div>
      </form>

      <section className="card filter-bar">
        <input
          type="text"
          placeholder="Search by User ID, name, or email..."
          value={filters.search}
          onChange={(e) => setFilters({ ...filters, search: e.target.value })}
        />
        <CustomSelect
          options={ROLE_FILTER_OPTIONS}
          value={filters.role}
          onChange={(val) => setFilters({ ...filters, role: val })}
          placeholder="All Roles"
        />
      </section>

      {loading ? (
        <p className="empty-state">Loading accounts...</p>
      ) : users.length === 0 ? (
        <p className="empty-state">No accounts match your filter.</p>
      ) : (
        <div className="ticket-list">
          {users.map((u) => {
            const isSelf = u.id === currentUserId;
            return (
              <article
                key={u.id}
                className={`card user-card ${u.isActive ? "" : "user-inactive"}`}
              >
                <div className="user-card-info">
                  <div className="user-card-title">
                    <span className="code-pill">{u.employeeCode}</span>
                    <strong>{u.fullName}</strong>
                    <span className={`badge badge-role-${u.role.toLowerCase()}`}>
                      {u.role}
                    </span>
                    {!u.isActive && <span className="badge badge-inactive">Inactive</span>}
                    {isSelf && <span className="badge badge-status">You</span>}
                  </div>
                  <p className="user-card-email">{u.email}</p>
                </div>

                <div className="user-card-controls">
                  {!isSelf && (
                    <>
                      <CustomSelect
                        options={ROLE_OPTIONS}
                        value={u.role}
                        onChange={(newRole) => handleRoleChange(u, newRole)}
                        placeholder="Role"
                      />
                      <button
                        type="button"
                        className={u.isActive ? "btn-danger-link" : "btn-secondary"}
                        onClick={() => handleStatusToggle(u)}
                      >
                        {u.isActive ? "Deactivate" : "Reactivate"}
                      </button>
                    </>
                  )}
                </div>
              </article>
            );
          })}
        </div>
      )}
    </div>
  );
}