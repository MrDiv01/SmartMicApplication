import { useEffect } from "react";
import { discount, money } from "../format";

export function Price({ price, compare }) {
  const off = discount(price, compare);
  return (
    <div className="price">
      <b>{money(price)}</b>
      {off > 0 && <s>{money(compare)}</s>}
      {off > 0 && <em>-{off}%</em>}
    </div>
  );
}

export function Stars({ value = 0 }) {
  return (
    <span className="stars" aria-label={`${value} ulduz`}>
      {[1, 2, 3, 4, 5].map((n) => (
        <i key={n} className={n <= Math.round(Number(value) || 0) ? "on" : ""}>★</i>
      ))}
    </span>
  );
}

export function Qty({ value, onChange, max = 99, min = 1 }) {
  return (
    <div className="qty">
      <button type="button" onClick={() => onChange(value - 1)} disabled={value <= min} aria-label="Azalt">−</button>
      <span>{value}</span>
      <button type="button" onClick={() => onChange(value + 1)} disabled={value >= max} aria-label="Artır">+</button>
    </div>
  );
}

export function Empty({ title, text, children }) {
  return (
    <div className="empty">
      <h2>{title}</h2>
      {text && <p>{text}</p>}
      {children}
    </div>
  );
}

export function Modal({ open, title, onClose, children, wide }) {
  useEffect(() => {
    if (!open) return undefined;
    document.body.classList.add("lock");
    return () => document.body.classList.remove("lock");
  }, [open]);
  if (!open) return null;
  return (
    <div className="modal-back" onMouseDown={onClose} role="presentation">
      <div className={`modal ${wide ? "wide" : ""}`} onMouseDown={(event) => event.stopPropagation()} role="dialog" aria-modal="true">
        <header>
          <h3>{title}</h3>
          <button type="button" className="icon-btn" onClick={onClose} aria-label="Bağla">×</button>
        </header>
        <div className="modal-body">{children}</div>
      </div>
    </div>
  );
}
