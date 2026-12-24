import "./primitives.css";
import React, { useEffect, useId, useRef, useState, type HTMLAttributes, type ButtonHTMLAttributes, type DialogHTMLAttributes, type ReactNode } from "react";

/**
 * EAOS-owned accessible primitives. Native platform elements are preferred
 * where they provide the required interaction model; styling remains token-driven.
 */

export interface DialogProps extends Omit<DialogHTMLAttributes<HTMLDialogElement>, "open" | "onClose"> {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  titleId?: string;
  descriptionId?: string;
  children: ReactNode;
}

export function Dialog({ open, onOpenChange, titleId, descriptionId, children, ...props }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);
  return (
    <dialog
      {...props}
      ref={ref}
      aria-labelledby={titleId}
      aria-describedby={descriptionId}
      onCancel={(event) => { props.onCancel?.(event); onOpenChange(false); }}
      onClose={() => onOpenChange(false)}
      className={["eaos-dialog", props.className].filter(Boolean).join(" ")}
    >
      {children}
    </dialog>
  );
}

export interface AlertDialogProps extends Omit<DialogProps, "role"> {
  title: ReactNode;
  description?: ReactNode;
  confirmLabel?: string;
  cancelLabel?: string;
  destructive?: boolean;
  onConfirm: () => void;
  onCancelAction?: () => void;
  busy?: boolean;
}

export function AlertDialog({
  title, description, confirmLabel = "Continue", cancelLabel = "Cancel",
  destructive = false, onConfirm, onCancelAction, busy = false,
  children, titleId, descriptionId, onOpenChange, ...props
}: AlertDialogProps) {
  const generatedId = useId();
  const resolvedTitleId = titleId ?? `${generatedId}-title`;
  const resolvedDescriptionId = descriptionId ?? (description ? `${generatedId}-description` : undefined);
  return (
    <Dialog
      {...props}
      role="alertdialog"
      titleId={resolvedTitleId}
      descriptionId={resolvedDescriptionId}
      onOpenChange={(next) => { if (!next) onCancelAction?.(); onOpenChange(next); }}
    >
      <header className="eaos-dialog__header">
        <h2 id={resolvedTitleId}>{title}</h2>
        {description ? <p id={resolvedDescriptionId}>{description}</p> : null}
      </header>
      {children}
      <footer className="eaos-dialog__footer">
        <button type="button" disabled={busy} onClick={() => { onCancelAction?.(); onOpenChange(false); }}>{cancelLabel}</button>
        <button type="button" disabled={busy} data-variant={destructive ? "danger" : "default"} onClick={onConfirm}>
          {busy ? "Working…" : confirmLabel}
        </button>
      </footer>
    </Dialog>
  );
}

export interface TooltipProps extends HTMLAttributes<HTMLSpanElement> {
  content: ReactNode;
  children: ReactNode;
}
export function Tooltip({ content, children, className, ...props }: TooltipProps) {
  const id = useId();
  return (
    <span {...props} className={["eaos-tooltip", className].filter(Boolean).join(" ")}>
      <span aria-describedby={id}>{children}</span>
      <span id={id} role="tooltip" className="eaos-tooltip__content">{content}</span>
    </span>
  );
}

export interface DropdownMenuProps extends HTMLAttributes<HTMLDetailsElement> {
  trigger: ReactNode;
  children: ReactNode;
  align?: "start" | "end";
}
export function DropdownMenu({ trigger, children, align = "start", className, ...props }: DropdownMenuProps) {
  return (
    <details {...props} className={["eaos-dropdown", `eaos-dropdown--${align}`, className].filter(Boolean).join(" ")}>
      <summary>{trigger}</summary>
      <div className="eaos-dropdown__content" role="menu">{children}</div>
    </details>
  );
}

export interface DropdownMenuItemProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  destructive?: boolean;
}
export function DropdownMenuItem({ destructive = false, className, ...props }: DropdownMenuItemProps) {
  return <button {...props} type={props.type ?? "button"} role="menuitem" data-variant={destructive ? "danger" : undefined} className={["eaos-dropdown__item", className].filter(Boolean).join(" ")} />;
}

export interface TabsProps extends HTMLAttributes<HTMLDivElement> {
  value: string;
  onValueChange: (value: string) => void;
  children: ReactNode;
  orientation?: "horizontal" | "vertical";
}
interface TabsContextValue { value: string; onValueChange: (value: string) => void; orientation: "horizontal" | "vertical"; }
const TabsContext = React.createContext<TabsContextValue | null>(null);
export function Tabs({ value, onValueChange, orientation = "horizontal", children, className, ...props }: TabsProps) {
  return (
    <TabsContext.Provider value={{ value, onValueChange, orientation }}>
      <div {...props} className={["eaos-tabs", className].filter(Boolean).join(" ")} data-orientation={orientation}>{children}</div>
    </TabsContext.Provider>
  );
}
export interface TabsListProps extends HTMLAttributes<HTMLDivElement> { children: ReactNode; }
export function TabsList({ children, className, ...props }: TabsListProps) {
  const context = React.useContext(TabsContext);
  const listRef = useRef<HTMLDivElement>(null);
  if (!context) throw new Error("TabsList must be used within Tabs.");
  function onKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    props.onKeyDown?.(event);
    if (event.defaultPrevented) return;
    const backward = context.orientation === "horizontal" ? "ArrowLeft" : "ArrowUp";
    const forward = context.orientation === "horizontal" ? "ArrowRight" : "ArrowDown";
    if (![backward, forward, "Home", "End"].includes(event.key)) return;
    const tabs = Array.from(listRef.current?.querySelectorAll<HTMLButtonElement>('[role="tab"]:not(:disabled)') ?? []);
    if (!tabs.length) return;
    const current = tabs.indexOf(document.activeElement as HTMLButtonElement);
    const next = event.key === "Home" ? 0 : event.key === "End" ? tabs.length - 1 :
      (current + (event.key === forward ? 1 : -1) + tabs.length) % tabs.length;
    event.preventDefault();
    tabs[next].focus();
    tabs[next].click();
  }
  return <div {...props} ref={listRef} role="tablist" aria-orientation={context.orientation} onKeyDown={onKeyDown} className={["eaos-tabs__list", className].filter(Boolean).join(" ")}>{children}</div>;
}
export interface TabsTriggerProps extends ButtonHTMLAttributes<HTMLButtonElement> { value: string; }
export function TabsTrigger({ value, children, className, ...props }: TabsTriggerProps) {
  const context = React.useContext(TabsContext);
  if (!context) throw new Error("TabsTrigger must be used within Tabs.");
  const selected = context.value === value;
  const panelId = `eaos-tab-panel-${value}`;
  const triggerId = `eaos-tab-${value}`;
  return <button {...props} type="button" role="tab" id={triggerId} aria-selected={selected} aria-controls={panelId} tabIndex={selected ? 0 : -1} className={["eaos-tabs__trigger", className].filter(Boolean).join(" ")} onClick={(event) => { props.onClick?.(event); if (!event.defaultPrevented) context.onValueChange(value); }}>{children}</button>;
}
export interface TabsContentProps extends HTMLAttributes<HTMLDivElement> { value: string; forceMount?: boolean; }
export function TabsContent({ value, forceMount = false, children, className, ...props }: TabsContentProps) {
  const context = React.useContext(TabsContext);
  if (!context) throw new Error("TabsContent must be used within Tabs.");
  const selected = context.value === value;
  if (!selected && !forceMount) return null;
  return <div {...props} role="tabpanel" id={`eaos-tab-panel-${value}`} aria-labelledby={`eaos-tab-${value}`} hidden={!selected} tabIndex={0} className={["eaos-tabs__content", className].filter(Boolean).join(" ")}>{children}</div>;
}

export interface AccordionProps extends HTMLAttributes<HTMLDivElement> {
  type?: "single" | "multiple";
  value?: string | string[];
  defaultValue?: string | string[];
  onValueChange?: (value: string | string[]) => void;
  collapsible?: boolean;
  children: ReactNode;
}
export function Accordion({ type = "single", value, defaultValue, onValueChange, collapsible = true, children, className, ...props }: AccordionProps) {
  const [internal, setInternal] = useState<string | string[]>(defaultValue ?? (type === "single" ? "" : []));
  const current = value ?? internal;
  const setCurrent = (next: string | string[]) => { if (value === undefined) setInternal(next); onValueChange?.(next); };
  return <div {...props} className={["eaos-accordion", className].filter(Boolean).join(" ")} data-type={type}>
    {React.Children.map(children, child => React.isValidElement<AccordionItemProps>(child)
      ? React.cloneElement(child, { expanded: type === "single" ? current === child.props.value : (current as string[]).includes(child.props.value), onExpandedChange: (expanded: boolean) => {
          if (type === "single") setCurrent(expanded ? child.props.value : (collapsible ? "" : current as string));
          else setCurrent(expanded ? [...(current as string[]), child.props.value] : (current as string[]).filter(item => item !== child.props.value));
        } })
      : child)}
  </div>;
}
export interface AccordionItemProps extends HTMLAttributes<HTMLDivElement> {
  value: string;
  expanded?: boolean;
  onExpandedChange?: (expanded: boolean) => void;
  children: ReactNode;
}
export function AccordionItem({ value, expanded = false, onExpandedChange, children, className, ...props }: AccordionItemProps) {
  return <details {...props} open={expanded} className={["eaos-accordion__item", className].filter(Boolean).join(" ")} onToggle={(event) => onExpandedChange?.(event.currentTarget.open)} data-value={value}>{children}</details>;
}
export function AccordionTrigger({ children, className, ...props }: HTMLAttributes<HTMLElement>) {
  return <summary {...props} className={["eaos-accordion__trigger", className].filter(Boolean).join(" ")}>{children}</summary>;
}
export function AccordionContent({ children, className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div {...props} className={["eaos-accordion__content", className].filter(Boolean).join(" ")}>{children}</div>;
}
