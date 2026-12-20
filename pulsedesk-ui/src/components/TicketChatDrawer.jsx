import { useEffect, useRef, useState } from "react";
import { ticketApi } from "../api/ticketApi";

export default function TicketChatDrawer({
  ticket,
  currentUser,
  onClose,
  onCommentAdded,
  onError,
}) {
  const [comments, setComments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState("");
  const [isInternalNote, setIsInternalNote] = useState(false);
  const [sending, setSending] = useState(false);
  const bottomRef = useRef(null);
  const onErrorRef = useRef(onError);

  useEffect(() => {
    onErrorRef.current = onError;
  }, [onError]);

  const canPostInternal =
    currentUser.role === "Admin" || currentUser.role === "Engineer";
  const isClosed = ticket.status === "Closed";

  useEffect(() => {
    let active = true;

    const load = async (silent) => {
      try {
        const data = await ticketApi.getComments(ticket.id);
        if (active) setComments(data);
      } catch (err) {
        if (active && !silent) {
          onErrorRef.current("Could not load conversation", err.message);
        }
      } finally {
        if (active && !silent) setLoading(false);
      }
    };

    load(false);
    const interval = setInterval(() => load(true), 4000);

    return () => {
      active = false;
      clearInterval(interval);
    };
  }, [ticket.id]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [comments.length]);

  useEffect(() => {
    const onKeyDown = (e) => {
      if (e.key === "Escape") onClose();
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [onClose]);

  const handleSend = async (e) => {
    e.preventDefault();
    const trimmed = message.trim();
    if (!trimmed || sending) return;

    setSending(true);
    try {
      const created = await ticketApi.addComment(ticket.id, {
        message: trimmed,
        isInternalNote: canPostInternal ? isInternalNote : false,
      });
      setComments((prev) => [...prev, created]);
      setMessage("");
      setIsInternalNote(false);
      onCommentAdded(ticket.id);
    } catch (err) {
      onErrorRef.current("Message Failed", err.message);
    } finally {
      setSending(false);
    }
  };

  const handleKeyDown = (e) => {
    if (e.key === "Enter" && !e.shiftKey) {
      e.preventDefault();
      handleSend(e);
    }
  };

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <aside
        className="chat-drawer"
        role="dialog"
        aria-modal="true"
        onClick={(e) => e.stopPropagation()}
      >
        <header className="chat-header">
          <div>
            <div className="chat-header-badges">
              <span className="ticket-id">{ticket.ticketNumber}</span>
              <span className={`badge badge-${ticket.priority.toLowerCase()}`}>
                {ticket.priority}
              </span>
              <span className="badge badge-status">{ticket.status}</span>
            </div>
            <h3>{ticket.title}</h3>
            <p className="chat-participants">
              User: <strong>{ticket.createdByName}</strong> • Engineer:{" "}
              <strong>{ticket.assignedToName || "Unassigned"}</strong>
            </p>
          </div>
          <button
            type="button"
            className="toast-close"
            onClick={onClose}
            aria-label="Close conversation"
          >
            ×
          </button>
        </header>

        <div className="chat-messages">
          {loading ? (
            <p className="chat-empty">Loading conversation...</p>
          ) : comments.length === 0 ? (
            <p className="chat-empty">
              No messages yet. Start the conversation below.
            </p>
          ) : (
            comments.map((c) => {
              const isMine = c.authorUserId === currentUser.id;
              return (
                <div
                  key={c.id}
                  className={`chat-bubble-row ${isMine ? "is-mine" : "is-other"}`}
                >
                  <div
                    className={`chat-bubble ${
                      c.isInternalNote
                        ? "bubble-internal"
                        : isMine
                          ? "bubble-mine"
                          : "bubble-other"
                    }`}
                  >
                    <div className="chat-meta">
                      <strong>{isMine ? "You" : c.authorName}</strong>
                      <span
                        className={`badge badge-role-${c.authorRole.toLowerCase()}`}
                      >
                        {c.authorRole}
                      </span>
                      {c.isInternalNote && (
                        <span className="badge badge-internal">Internal Note</span>
                      )}
                    </div>
                    <p className="chat-text">{c.message}</p>
                    <span className="chat-time">
                      {new Date(c.createdAtUtc).toLocaleTimeString([], {
                        hour: "2-digit",
                        minute: "2-digit",
                      })}
                    </span>
                  </div>
                </div>
              );
            })
          )}
          <div ref={bottomRef} />
        </div>

        {isClosed ? (
          <div className="chat-closed-banner">
            This ticket is closed. Conversation is read-only.
          </div>
        ) : (
          <form className="chat-composer" onSubmit={handleSend}>
            {canPostInternal && (
              <label className="internal-toggle">
                <input
                  type="checkbox"
                  checked={isInternalNote}
                  onChange={(e) => setIsInternalNote(e.target.checked)}
                />
                <span>Internal Note (visible only to Admin &amp; Engineer)</span>
              </label>
            )}
            <div className="chat-input-row">
              <textarea
                rows={2}
                placeholder={
                  isInternalNote
                    ? "Write a private internal note..."
                    : "Write a reply... (Enter to send, Shift+Enter for new line)"
                }
                value={message}
                onChange={(e) => setMessage(e.target.value)}
                onKeyDown={handleKeyDown}
                maxLength={1500}
              />
              <button
                type="submit"
                disabled={sending || !message.trim()}
                className={isInternalNote ? "btn-warning" : ""}
              >
                {sending ? "..." : isInternalNote ? "Add Note" : "Send"}
              </button>
            </div>
          </form>
        )}
      </aside>
    </div>
  );
}