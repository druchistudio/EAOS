import React, { useEffect, useRef, type ReactNode } from "react";
import { createPortal } from "react-dom";

const dialogStyle = `
.eaos-dialog-backdrop { position: fixed; inset: 0; z-index: 90; display: flex; align-items: flex-end; justify-content: center; padding: 12px; background: color-mix(in srgb, var(--color-foreground, #111111) 32%, transparent); }
.eaos-dialog-panel { width: min(28rem, 100%); max-height: calc(100dvh - 24px); overflow: auto; padding: 12px; border: 1px solid var(--color-input, #d5deea); border-radius: 8px; background: var(--color-surface, #ffffff); color: var(--color-foreground, #111111); }
.eaos-dialog-title { display: flex; align-items: center; justify-content: space-between; gap: 8px; margin: 0 0 12px; }
.eaos-dialog-title h2 { margin: 0; font-size: var(--eaos-role-panel-title-text-size, 1.125rem); line-height: var(--eaos-role-panel-title-text-line-height, 1.3); }
@media (min-width: 640px) { .eaos-dialog-backdrop { align-items: center; } }
`;

const themeTokens = [
  "--color-background",
  "--color-surface",
  "--color-foreground",
  "--color-input",
  "--color-primary",
  "--color-muted-foreground",
  "--color-focus",
  "--color-danger",
  "--color-success",
  "--color-secondary",
  "--color-placeholder-foreground",
  "--eaos-font-body"
];

export interface DialogProps {
  open: boolean;
  title: string;
  onClose: () => void;
  children: ReactNode;
}

/**
 * Shared modal. Escape and a click on the backdrop call `onClose`.
 * The panel scrolls inside the viewport.
 */
export function Dialog({ open, title, onClose, children }: DialogProps) {
  const panelRef = useRef<HTMLDivElement>(null);
  const onCloseRef = useRef(onClose);
  onCloseRef.current = onClose;
  useEffect(() => {
    if (!open) return;
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const panel = panelRef.current;
    const source = document.querySelector(".eaos-admin-shell") ?? document.querySelector(".eaos-data-table");
    if (panel && source instanceof HTMLElement) {
      const computed = getComputedStyle(source);
      for (const token of themeTokens) {
        const value = computed.getPropertyValue(token);
        if (value) panel.style.setProperty(token, value);
      }
    }
    const frame = requestAnimationFrame(() => {
      panel?.querySelector<HTMLElement>("input:not([disabled]), select:not([disabled]), textarea:not([disabled]), button:not([disabled])")?.focus();
    });
    function onKey(event: KeyboardEvent) {
      if (event.key !== "Escape") return;
      event.preventDefault();
      onCloseRef.current();
    }
    document.addEventListener("keydown", onKey);
    return () => {
      cancelAnimationFrame(frame);
      document.removeEventListener("keydown", onKey);
      previous?.focus();
    };
  }, [open]);
  if (!open || typeof document === "undefined") return null;
  return createPortal(
    <div
      className="eaos-dialog-backdrop"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose();
      }}
    >
      <style>{dialogStyle}</style>
      <div ref={panelRef} role="dialog" aria-modal="true" aria-label={title} tabIndex={-1} className="eaos-dialog-panel">
        <div className="eaos-dialog-title">
          <h2 data-typography-role="dialog-title">{title}</h2>
        </div>
        {children}
      </div>
    </div>,
    document.body
  );
}
