import { useState } from "react";
import CustomSelect from "./CustomSelect";

const INITIAL_FORM = {
  title: "",
  description: "",
  priority: "Medium",
};

const PRIORITY_OPTIONS = [
  { value: "Critical", label: "Critical", sublabel: "4-hour SLA response target" },
  { value: "High", label: "High", sublabel: "12-hour SLA response target" },
  { value: "Medium", label: "Medium", sublabel: "24-hour SLA response target" },
  { value: "Low", label: "Low", sublabel: "72-hour SLA response target" },
];

export default function TicketForm({ onCreate }) {
  const [form, setForm] = useState(INITIAL_FORM);
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      await onCreate(form);
      setForm(INITIAL_FORM);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form className="card form-grid" onSubmit={handleSubmit}>
      <h2>Raise New Incident</h2>

      <input
        type="text"
        placeholder="Incident title (min 5 chars)"
        value={form.title}
        onChange={(e) => setForm({ ...form, title: e.target.value })}
        required
        minLength={5}
      />

      <textarea
        placeholder="Impact & troubleshooting details (min 10 chars)"
        rows={3}
        value={form.description}
        onChange={(e) => setForm({ ...form, description: e.target.value })}
        required
        minLength={10}
      />

      <div className="form-row">
        <CustomSelect
          options={PRIORITY_OPTIONS}
          value={form.priority}
          onChange={(val) => setForm({ ...form, priority: val })}
          placeholder="Select Priority"
        />

        <button type="submit" disabled={submitting}>
          {submitting ? "Creating..." : "Create Ticket"}
        </button>
      </div>
    </form>
  );
}