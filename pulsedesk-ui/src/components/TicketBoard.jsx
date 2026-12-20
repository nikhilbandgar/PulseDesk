import { useState } from "react";
import CustomSelect from "./CustomSelect";

function getAllowedActions(ticket, role) {
  if (role === "Engineer") {
    if (ticket.status === "Open" && ticket.assignedToUserId) {
      return [{ label: "Start Work", status: "InProgress" }];
    }
    if (ticket.status === "InProgress") {
      return [{ label: "Mark Resolved", status: "Resolved" }];
    }
    return [];
  }

  if (role === "User") {
    if (ticket.status === "Resolved") {
      return [
        { label: "Confirm & Close", status: "Closed" },
        { label: "Reopen Issue", status: "InProgress" },
      ];
    }
    return [];
  }

  if (role === "Admin") {
    if (ticket.status === "Open" && ticket.assignedToUserId) {
      return [{ label: "Start Work", status: "InProgress" }];
    }
    if (ticket.status === "InProgress") {
      return [{ label: "Mark Resolved", status: "Resolved" }];
    }
    if (ticket.status === "Resolved") {
      return [
        { label: "Close Ticket", status: "Closed" },
        { label: "Reopen", status: "InProgress" },
      ];
    }
  }

  return [];
}

export default function TicketBoard({
  tickets,
  currentUser,
  engineers,
  onAssign,
  onTransition,
  onDeleteRequest,
  onOpenChat
}) {
  const [selectedEngineers, setSelectedEngineers] = useState({});

  if (tickets.length === 0) {
    return (
      <p className="empty-state">
        {currentUser.role === "Engineer"
          ? "No tickets are currently assigned to you."
          : "No incidents match the current filters."}
      </p>
    );
  }

  const engineerOptions = engineers.map((eng) => ({
  value: String(eng.id),
  label: eng.employeeCode ? `${eng.fullName} (${eng.employeeCode})` : eng.fullName,
  sublabel: eng.email,
}));

  return (
    <div className="ticket-list">
      {tickets.map((t) => {
        const actions = getAllowedActions(t, currentUser.role);
        const chosenEngineerId =
          selectedEngineers[t.id] ?? (t.assignedToUserId ? String(t.assignedToUserId) : "");

        return (
          <article key={t.id} className={`card ticket-card priority-${t.priority.toLowerCase()}`}>
            <div className="ticket-header">
              <div>
                <span className="ticket-id">{t.ticketNumber}</span>
                <span className={`badge badge-${t.priority.toLowerCase()}`}>{t.priority}</span>
                <span className="badge badge-status">{t.status}</span>
                {t.isSlaBreached && <span className="badge badge-breach">SLA BREACHED</span>}
              </div>

              {currentUser.role === "Admin" && (
                <button className="btn-danger-link" onClick={() => onDeleteRequest(t)}>
                  Delete
                </button>
              )}
            </div>

            <h3>{t.title}</h3>
            <p className="ticket-desc">{t.description}</p>

            <div className="ticket-meta">
              <span>Raised By: <strong>{t.createdByName}</strong></span>
              <span>Engineer: <strong>{t.assignedToName || "Unassigned"}</strong></span>
              <span>SLA Due: <strong>{new Date(t.slaDueAtUtc).toLocaleString()}</strong></span>
            </div>

            {currentUser.role === "Admin" && t.status !== "Closed" && (
              <div className="assign-row">
                <CustomSelect
                  options={engineerOptions}
                  value={chosenEngineerId}
                  onChange={(val) =>
                    setSelectedEngineers({ ...selectedEngineers, [t.id]: val })
                  }
                  placeholder="Select an Engineer..."
                  showAvatar
                />
                <button
                  type="button"
                  disabled={!chosenEngineerId}
                  onClick={() => onAssign(t, Number(chosenEngineerId))}
                >
                  {t.assignedToUserId ? "Reassign" : "Assign Engineer"}
                </button>
              </div>
            )}

            <div className="ticket-actions">
              <button
                type="button"
                className="btn-secondary"
                onClick={() => onOpenChat(t)}
              >
                Chat ({t.commentCount ?? 0})
              </button>

              {actions.map((action) => (
                <button
                  key={action.status}
                  onClick={() => onTransition(t, action.status)}
                >
                  {action.label}
                </button>
              ))}

              {t.status === "Open" && !t.assignedToUserId && (
                <span className="hint-text">Waiting for Admin to assign an Engineer...</span>
              )}
            </div>
            
          </article>
        );
      })}
    </div>
  );
}