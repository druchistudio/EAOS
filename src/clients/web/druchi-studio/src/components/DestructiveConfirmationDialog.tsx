import { useId, useState, type FormEvent, type ReactNode } from "react";
import { X } from "lucide-react";
import { Button } from "@eaos/ui";
import { useDialogBehavior } from "./dialogBehavior";

export function confirmationMatches(expected: string, typed: string) {
  return typed.trim() === expected;
}

export function DestructiveConfirmationDialog({
  title,
  warning,
  targetLabel,
  targetName,
  instruction,
  expectedValue,
  confirmLabel,
  cancelLabel = "Cancel",
  placeholder,
  inputLabel,
  closeLabel = "Close dialog",
  busy = false,
  children,
  onConfirm,
  onCancel
}: {
  title: string;
  warning: string;
  targetLabel?: string;
  targetName?: string;
  instruction: string;
  expectedValue: string;
  confirmLabel: string;
  cancelLabel?: string;
  placeholder?: string;
  inputLabel?: string;
  closeLabel?: string;
  busy?: boolean;
  children?: ReactNode;
  onConfirm: () => void;
  onCancel: () => void;
}) {
  const titleId = useId();
  const warningId = useId();
  const inputId = useId();
  const dialogRef = useDialogBehavior(onCancel);
  const [typed, setTyped] = useState("");
  const confirmed = confirmationMatches(expectedValue, typed);

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!confirmed || busy)
      return;
    onConfirm();
  }

  return <div className="modal-backdrop">
    <div className="modal workbench-modal destructive-dialog" role="dialog" aria-modal="true" aria-labelledby={titleId} aria-describedby={warningId} ref={dialogRef}>
      <div className="destructive-dialog-title">
        <h2 id={titleId}>{title}</h2>
        <Button action="close" size="sm" onClick={onCancel} aria-label={closeLabel} title={closeLabel}>
          <X size={16} aria-hidden="true" />
        </Button>
      </div>
      <div className="destructive-dialog-body">
        <p id={warningId}>{warning}</p>
        {targetName && <p>{targetLabel ?? "Item"}: <strong>{targetName}</strong></p>}
        {children}
        <form onSubmit={submit}>
          <label className="confirm-field" htmlFor={inputId}>
            {instruction}
            <input id={inputId} aria-label={inputLabel ?? instruction} placeholder={placeholder} value={typed} onChange={event => setTyped(event.target.value)} />
          </label>
          <div className="modal-actions">
            <Button action="cancel" onClick={onCancel}>{cancelLabel}</Button>
            <Button action="delete" type="submit" disabled={busy || !confirmed}>{confirmLabel}</Button>
          </div>
        </form>
      </div>
    </div>
  </div>;
}

