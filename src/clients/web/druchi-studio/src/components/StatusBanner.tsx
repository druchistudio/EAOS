import { useEffect, useState, type ReactNode } from "react";
import { X } from "lucide-react";

export type StatusTone = "neutral" | "success" | "warning" | "error";

export function StatusBanner({ tone = "neutral", message, onDismiss, action }: {
  tone?: StatusTone;
  message: string;
  onDismiss?: () => void;
  action?: ReactNode;
}) {
  const [hidden, setHidden] = useState(false);
  useEffect(() => {
    setHidden(false);
  }, [message]);
  if (!message || hidden)
    return null;
  return <div className={tone === "neutral" ? "screen-notice" : `screen-notice ${tone}`} role={tone === "error" ? "alert" : "status"}>
    <span>{message}</span>
    <span className="banner-actions">
      {action}
      <button className="icon-btn banner-dismiss" type="button" aria-label="Dismiss message" onClick={() => { setHidden(true); onDismiss?.(); }}>
        <X size={16} aria-hidden="true" />
      </button>
    </span>
  </div>;
}
