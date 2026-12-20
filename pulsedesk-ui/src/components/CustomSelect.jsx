import { useEffect, useRef, useState } from "react";

function getInitials(text = "") {
  return text
    .split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map((word) => word[0].toUpperCase())
    .join("");
}

export default function CustomSelect({
  options = [],
  value = "",
  onChange,
  placeholder = "Select an option",
  showAvatar = false,
}) {
  const [open, setOpen] = useState(false);
  const containerRef = useRef(null);

  const selected = options.find((opt) => String(opt.value) === String(value));

  useEffect(() => {
    const handleClickOutside = (e) => {
      if (containerRef.current && !containerRef.current.contains(e.target)) {
        setOpen(false);
      }
    };
    const handleEscape = (e) => {
      if (e.key === "Escape") setOpen(false);
    };

    document.addEventListener("mousedown", handleClickOutside);
    document.addEventListener("keydown", handleEscape);
    return () => {
      document.removeEventListener("mousedown", handleClickOutside);
      document.removeEventListener("keydown", handleEscape);
    };
  }, []);

  return (
    <div
      ref={containerRef}
      className={`custom-select ${open ? "is-open" : ""}`}
    >
      <button
        type="button"
        className="custom-select-trigger"
        onClick={() => setOpen((prev) => !prev)}
        aria-haspopup="listbox"
        aria-expanded={open}
      >
        <span className="custom-select-value">
          {selected ? (
            <>
              {showAvatar && (
                <span className="select-avatar">{getInitials(selected.label)}</span>
              )}
              <span>{selected.label}</span>
            </>
          ) : (
            <span className="custom-select-placeholder">{placeholder}</span>
          )}
        </span>
        <span className={`select-chevron ${open ? "rotated" : ""}`}>▾</span>
      </button>

      {open && (
        <ul className="custom-select-menu" role="listbox">
          {options.map((opt) => {
            const isSelected = String(opt.value) === String(value);
            return (
              <li
                key={opt.value}
                role="option"
                aria-selected={isSelected}
                className={`custom-select-option ${isSelected ? "selected" : ""}`}
                onClick={() => {
                  onChange(opt.value);
                  setOpen(false);
                }}
              >
                <div className="option-main">
                  {showAvatar && opt.value !== "" && (
                    <span className="select-avatar">{getInitials(opt.label)}</span>
                  )}
                  <div className="option-text">
                    <span className="option-label">{opt.label}</span>
                    {opt.sublabel && (
                      <span className="option-sublabel">{opt.sublabel}</span>
                    )}
                  </div>
                </div>
                {isSelected && <span className="option-check">✓</span>}
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}