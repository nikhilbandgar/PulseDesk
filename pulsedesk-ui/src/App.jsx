import { useCallback, useEffect, useRef, useState } from "react";
import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import {
  HUB_URL,
  authApi,
  clearAuth,
  getStoredAuth,
  notificationApi,
  saveAuth,
  ticketApi,
} from "./api/ticketApi";
import LoginPage from "./components/LoginPage";
import TicketForm from "./components/TicketForm";
import TicketBoard from "./components/TicketBoard";
import CustomSelect from "./components/CustomSelect";
import ToastContainer from "./components/ToastContainer";
import ConfirmModal from "./components/ConfirmModal";
import TicketChatDrawer from "./components/TicketChatDrawer";
import NotificationBell from "./components/NotificationBell";
import UserManagementPanel from "./components/UserManagementPanel";
import "./App.css";

const STATUS_FILTER_OPTIONS = [
  { value: "", label: "All Statuses" },
  { value: "Open", label: "Open" },
  { value: "InProgress", label: "In Progress" },
  { value: "Resolved", label: "Resolved" },
  { value: "Closed", label: "Closed" },
];

const PRIORITY_FILTER_OPTIONS = [
  { value: "", label: "All Priorities" },
  { value: "Critical", label: "Critical" },
  { value: "High", label: "High" },
  { value: "Medium", label: "Medium" },
  { value: "Low", label: "Low" },
];

function getToastTypeForNotification(type) {
  if (type === "SlaBreached") return "error";
  if (type === "SlaWarning" || type === "TicketReopened" || type === "InternalNote") {
    return "warning";
  }
  if (type === "TicketResolved" || type === "TicketClosed" || type === "TicketAssigned") {
    return "success";
  }
  return "info";
}

export default function App() {
  const [auth, setAuth] = useState(() => getStoredAuth());
  const [tickets, setTickets] = useState([]);
  const [engineers, setEngineers] = useState([]);
  const [notifications, setNotifications] = useState([]);
  const [filters, setFilters] = useState({ status: "", priority: "", search: "" });
  const [loading, setLoading] = useState(false);
  const [toasts, setToasts] = useState([]);
  const [ticketToDelete, setTicketToDelete] = useState(null);
  const [activeChatTicket, setActiveChatTicket] = useState(null);
  const [activeTab, setActiveTab] = useState("tickets");

  const dismissToast = useCallback((id) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  const pushToast = useCallback(
    (type, title, message = "", durationMs = 4500) => {
      const id = Date.now() + Math.random();
      setToasts((prev) => [...prev, { id, type, title, message }]);
      setTimeout(() => dismissToast(id), durationMs);
    },
    [dismissToast]
  );

  const handleLogout = useCallback(() => {
    clearAuth();
    setAuth(null);
    setTickets([]);
    setEngineers([]);
    setNotifications([]);
    setTicketToDelete(null);
    setActiveChatTicket(null);
    setActiveTab("tickets");
  }, []);

  const loadTickets = useCallback(
    async ({ silent = false } = {}) => {
      if (!auth?.token) return;
      if (!silent) setLoading(true);
      try {
        const data = await ticketApi.getAll(filters);
        setTickets(data);
      } catch (err) {
        if (err.status === 401) {
          pushToast("warning", "Session Expired", "Please sign in again.");
          handleLogout();
          return;
        }
        if (!silent) pushToast("error", "Failed to Load Tickets", err.message);
      } finally {
        if (!silent) setLoading(false);
      }
    },
    [auth?.token, filters, handleLogout, pushToast]
  );

  const loadTicketsRef = useRef(loadTickets);
  const pushToastRef = useRef(pushToast);

  useEffect(() => {
    loadTicketsRef.current = loadTickets;
  }, [loadTickets]);

  useEffect(() => {
    pushToastRef.current = pushToast;
  }, [pushToast]);

  useEffect(() => {
    if (!auth?.token) return;
    const timer = setTimeout(() => loadTickets(), 250);
    return () => clearTimeout(timer);
  }, [auth?.token, loadTickets]);

  const loadEngineers = useCallback(() => {
    if (auth?.user?.role !== "Admin") return;
    authApi
      .getEngineers()
      .then(setEngineers)
      .catch((err) =>
        pushToastRef.current("error", "Could not load engineers", err.message)
      );
  }, [auth?.user?.role]);

  useEffect(() => {
    loadEngineers();
  }, [loadEngineers]);

  useEffect(() => {
    if (!auth?.token) return;

    let cancelled = false;

    notificationApi
      .getAll()
      .then((items) => {
        if (!cancelled) setNotifications(items);
      })
      .catch(() => {});

    const connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, {
        accessTokenFactory: () => auth.token,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on("ReceiveNotification", (notif) => {
      if (cancelled) return;
      setNotifications((prev) => [notif, ...prev].slice(0, 30));
      pushToastRef.current(
        getToastTypeForNotification(notif.type),
        notif.title,
        notif.message,
        6000
      );
      loadTicketsRef.current({ silent: true });
    });

    connection.start().catch((err) => {
      if (!cancelled) console.warn("SignalR connection failed:", err);
    });

    return () => {
      cancelled = true;
      connection.stop();
    };
  }, [auth?.token]);

  const handleLoginSuccess = (authData) => {
    saveAuth(authData);
    setAuth(authData);
    pushToast(
      "success",
      `Welcome, ${authData.user.fullName}`,
      `Signed in as ${authData.user.role}`
    );
  };

  const handleCreate = async (payload) => {
    try {
      const created = await ticketApi.create(payload);
      pushToast("success", "Incident Created", `${created.ticketNumber} has been logged.`);
      await loadTickets();
    } catch (err) {
      pushToast("error", "Creation Failed", err.message);
      throw err;
    }
  };

  const handleAssign = async (ticket, engineerId) => {
    try {
      const updated = await ticketApi.assign(ticket.id, {
        engineerId,
        rowVersion: ticket.rowVersion,
      });
      pushToast(
        "success",
        "Engineer Assigned",
        `${updated.ticketNumber} assigned to ${updated.assignedToName}.`
      );
      await loadTickets();
    } catch (err) {
      if (err.status === 409) {
        pushToast("warning", "Concurrency Conflict", err.message, 6500);
        await loadTickets();
      } else {
        pushToast("error", "Assignment Failed", err.message);
      }
    }
  };

  const handleTransition = async (ticket, newStatus) => {
    try {
      const updated = await ticketApi.updateStatus(ticket.id, {
        newStatus,
        rowVersion: ticket.rowVersion,
      });
      pushToast(
        "success",
        "Status Updated",
        `${updated.ticketNumber} moved to ${updated.status}.`
      );
      await loadTickets();
    } catch (err) {
      if (err.status === 409) {
        pushToast("warning", "Concurrency Conflict", err.message, 6500);
        await loadTickets();
      } else {
        pushToast("error", "Update Blocked", err.message);
      }
    }
  };

  const handleConfirmDelete = async () => {
    if (!ticketToDelete) return;
    const target = ticketToDelete;
    setTicketToDelete(null);

    try {
      await ticketApi.remove(target.id);
      setTickets((prev) => prev.filter((t) => t.id !== target.id));
      pushToast("success", "Ticket Deleted", `${target.ticketNumber} was removed.`);
    } catch (err) {
      pushToast("error", "Delete Failed", err.message);
    }
  };

  const handleCommentAdded = useCallback((ticketId) => {
    setTickets((prev) =>
      prev.map((t) =>
        t.id === ticketId ? { ...t, commentCount: (t.commentCount ?? 0) + 1 } : t
      )
    );
  }, []);

  const handleMarkNotificationRead = async (id) => {
    setNotifications((prev) =>
      prev.map((n) => (n.id === id ? { ...n, isRead: true } : n))
    );
    try {
      await notificationApi.markRead(id);
    } catch {
      // Non-critical UI sync
    }
  };

  const handleMarkAllRead = async () => {
    setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })));
    try {
      await notificationApi.markAllRead();
    } catch {
      // Non-critical UI sync
    }
  };

  const handleSelectNotification = (notif) => {
    const matchingTicket = tickets.find((t) => t.id === notif.ticketId);
    if (matchingTicket) {
      setActiveChatTicket(matchingTicket);
    }
  };

  if (!auth?.token) {
    return (
      <>
        <ToastContainer toasts={toasts} onDismiss={dismissToast} />
        <LoginPage onLoginSuccess={handleLoginSuccess} />
      </>
    );
  }

  const { user } = auth;
  const openCount = tickets.filter(
    (t) => t.status === "Open" || t.status === "InProgress"
  ).length;
  const breachedCount = tickets.filter((t) => t.isSlaBreached).length;

  const currentChatTicket = activeChatTicket
    ? tickets.find((t) => t.id === activeChatTicket.id) ?? activeChatTicket
    : null;

  return (
    <div className="container">
      <ToastContainer toasts={toasts} onDismiss={dismissToast} />

      <ConfirmModal
        open={Boolean(ticketToDelete)}
        title={`Delete ${ticketToDelete?.ticketNumber}?`}
        message={`Are you sure you want to permanently delete "${ticketToDelete?.title}"? This action cannot be undone.`}
        confirmLabel="Yes, Delete Ticket"
        danger
        onConfirm={handleConfirmDelete}
        onCancel={() => setTicketToDelete(null)}
      />

      {currentChatTicket && (
        <TicketChatDrawer
          key={currentChatTicket.id}
          ticket={currentChatTicket}
          currentUser={user}
          onClose={() => setActiveChatTicket(null)}
          onCommentAdded={handleCommentAdded}
          onError={(title, msg) => pushToast("error", title, msg)}
        />
      )}

      <header className="top-bar">
        <div>
          <h1>PulseDesk</h1>
          <p>
            Signed in as <strong>{user.fullName}</strong>{" "}
            {user.employeeCode && (
              <span className="code-pill">{user.employeeCode}</span>
            )}{" "}
            <span className={`badge badge-role-${user.role.toLowerCase()}`}>
              {user.role}
            </span>
          </p>
        </div>

        <div className="header-right">
          <div className="kpi-strip">
            <div className="kpi">
              <span>Total</span>
              <strong>{tickets.length}</strong>
            </div>
            <div className="kpi">
              <span>Active</span>
              <strong>{openCount}</strong>
            </div>
            <div className="kpi kpi-alert">
              <span>Breached</span>
              <strong>{breachedCount}</strong>
            </div>
          </div>

          <NotificationBell
            notifications={notifications}
            onMarkRead={handleMarkNotificationRead}
            onMarkAllRead={handleMarkAllRead}
            onSelectNotification={handleSelectNotification}
          />

          <button className="btn-secondary" onClick={handleLogout}>
            Logout
          </button>
        </div>
      </header>

      {user.role === "Admin" && (
        <nav className="tab-strip">
          <button
            type="button"
            className={`tab-btn ${activeTab === "tickets" ? "is-active" : ""}`}
            onClick={() => setActiveTab("tickets")}
          >
            Tickets Board
          </button>
          <button
            type="button"
            className={`tab-btn ${activeTab === "users" ? "is-active" : ""}`}
            onClick={() => setActiveTab("users")}
          >
            Manage Users &amp; Roles
          </button>
        </nav>
      )}

      {activeTab === "users" && user.role === "Admin" ? (
        <UserManagementPanel
          currentUserId={user.id}
          onUsersChanged={loadEngineers}
          onNotify={pushToast}
        />
      ) : (
        <>
          {(user.role === "User" || user.role === "Admin") && (
            <TicketForm onCreate={handleCreate} />
          )}

          <section className="card filter-bar">
            <input
              type="text"
              placeholder="Search by ID, title, requester, or engineer..."
              value={filters.search}
              onChange={(e) => setFilters({ ...filters, search: e.target.value })}
            />
            <CustomSelect
              options={STATUS_FILTER_OPTIONS}
              value={filters.status}
              onChange={(val) => setFilters({ ...filters, status: val })}
              placeholder="All Statuses"
            />
            <CustomSelect
              options={PRIORITY_FILTER_OPTIONS}
              value={filters.priority}
              onChange={(val) => setFilters({ ...filters, priority: val })}
              placeholder="All Priorities"
            />
          </section>

          {loading ? (
            <p className="empty-state">Loading incidents...</p>
          ) : (
            <TicketBoard
              tickets={tickets}
              currentUser={user}
              engineers={engineers}
              onAssign={handleAssign}
              onTransition={handleTransition}
              onDeleteRequest={setTicketToDelete}
              onOpenChat={setActiveChatTicket}
            />
          )}
        </>
      )}
    </div>
  );
}