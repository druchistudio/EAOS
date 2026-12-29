/// <reference path="./css.d.ts" />
import "./primitives.css";
import React, { useEffect, useId, useRef, useState, type HTMLAttributes, type ButtonHTMLAttributes, type DialogHTMLAttributes, type ReactNode } from "react";

export interface DialogProps extends Omit<DialogHTMLAttributes<HTMLDialogElement>, "open" | "onClose"> {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  titleId?: string;
  descriptionId?: string;
  children: ReactNode;
}
export function Dialog({ open, onOpenChange, titleId, descriptionId, children, onCancel, ...props }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null);
  const openChangeRef = useRef(onOpenChange);
  const isOpenRef = useRef(open);
  const sessionOpenRef = useRef(false);
  const openerRef = useRef<HTMLElement | null>(null);
  openChangeRef.current = onOpenChange;
  const restoreOpener = () => {
    const opener = openerRef.current;
    if (!opener) return;
    const focusOpener = () => { if (opener.isConnected) opener.focus(); };
    focusOpener();
    queueMicrotask(focusOpener);
    window.setTimeout(focusOpener, 0);
  };
  useEffect(() => {
    const remember = (event: Event) => {
      const target = event.target;
      if (!(target instanceof HTMLElement) || target === document.body) return;
      if (ref.current?.contains(target)) return;
      openerRef.current = target;
    };
    document.addEventListener("focusin", remember);
    document.addEventListener("pointerdown", remember);
    return () => {
      document.removeEventListener("focusin", remember);
      document.removeEventListener("pointerdown", remember);
    };
  }, []);
  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      if (!sessionOpenRef.current) {
        const active = document.activeElement;
        if (active instanceof HTMLElement && active !== document.body && !dialog.contains(active)) openerRef.current = active;
        sessionOpenRef.current = true;
      }
      isOpenRef.current = true;
      dialog.showModal();
    }
    if (!open && sessionOpenRef.current) {
      isOpenRef.current = false;
      sessionOpenRef.current = false;
      if (dialog.open) dialog.close();
      restoreOpener();
    }
  }, [open]);
  return <dialog {...props} ref={ref} aria-labelledby={titleId} aria-describedby={descriptionId}
    onCancel={(event) => {
      onCancel?.(event);
      if (event.defaultPrevented) return;
      event.preventDefault();
      openChangeRef.current(false);
    }}
    onClose={() => {
      if (isOpenRef.current) { isOpenRef.current = false; openChangeRef.current(false); }
      restoreOpener();
    }}
    className={["eaos-dialog", props.className].filter(Boolean).join(" ")}>{children}</dialog>;
}

export interface AlertDialogProps extends Omit<DialogProps, "role" | "title" | "children"> {
  title: ReactNode; children?: ReactNode; description?: ReactNode; confirmLabel?: string; cancelLabel?: string;
  destructive?: boolean; onConfirm: () => void; onCancelAction?: () => void; busy?: boolean;
}
export function AlertDialog({ title, description, confirmLabel = "Continue", cancelLabel = "Cancel", destructive = false,
  onConfirm, onCancelAction, busy = false, children, titleId, descriptionId, onOpenChange, ...props }: AlertDialogProps) {
  const generatedId = useId();
  const titleRef = titleId ?? `${generatedId}-title`;
  const descriptionRef = descriptionId ?? (description ? `${generatedId}-description` : undefined);
  const cancelRef = useRef(onCancelAction);
  cancelRef.current = onCancelAction;
  const handleOpenChange = (next: boolean) => { if (!next) cancelRef.current?.(); onOpenChange(next); };
  return <Dialog {...props} role="alertdialog" titleId={titleRef} descriptionId={descriptionRef}
    onOpenChange={handleOpenChange}>
    <header className="eaos-dialog__header"><h2 id={titleRef} data-typography-role="dialog-title">{title}</h2>{description ? <p id={descriptionRef} data-typography-role="dialog-description">{description}</p> : null}</header>
    {children}
    <footer className="eaos-dialog__footer">
      <button type="button" data-typography-role="button-label" disabled={busy} onClick={() => handleOpenChange(false)}>{cancelLabel}</button>
      <button type="button" data-typography-role="button-label" disabled={busy} data-variant={destructive ? "danger" : "default"} onClick={onConfirm}>{busy ? "Working…" : confirmLabel}</button>
    </footer>
  </Dialog>;
}

export interface TooltipProps extends Omit<HTMLAttributes<HTMLSpanElement>, "content"> { content: ReactNode; children: ReactNode; }
export function Tooltip({ content, children, className, ...props }: TooltipProps) {
  const id = useId();
  const trigger = React.isValidElement<{ "aria-describedby"?: string }>(children)
    ? React.cloneElement(children, { "aria-describedby": [children.props["aria-describedby"], id].filter(Boolean).join(" ") })
    : <span tabIndex={0} aria-describedby={id}>{children}</span>;
  return <span {...props} className={["eaos-tooltip", className].filter(Boolean).join(" ")}>
    {trigger}<span id={id} role="tooltip" data-typography-role="tooltip-text" className="eaos-tooltip__content">{content}</span>
  </span>;
}

export interface DropdownMenuProps extends HTMLAttributes<HTMLDetailsElement> { trigger: ReactNode; children: ReactNode; align?: "start" | "end"; }
export function DropdownMenu({ trigger, children, align = "start", className, onToggle, ...props }: DropdownMenuProps) {
  const rootRef = useRef<HTMLDetailsElement>(null);
  const triggerRef = useRef<HTMLElement | null>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const [expanded, setExpanded] = useState(false);
  useEffect(() => {
    if (!expanded) return;
    const root = rootRef.current;
    const closeOutside = (event: PointerEvent) => { if (root && !root.contains(event.target as Node)) setExpanded(false); };
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") { event.preventDefault(); setExpanded(false); triggerRef.current?.focus(); return; }
      const items = Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role="menuitem"]:not(:disabled)') ?? []);
      if (!items.length) return;
      const current = items.indexOf(document.activeElement as HTMLElement);
      let next = -1;
      if (event.key === "ArrowDown") next = (current + 1 + items.length) % items.length;
      if (event.key === "ArrowUp") next = (current - 1 + items.length) % items.length;
      if (event.key === "Home") next = 0;
      if (event.key === "End") next = items.length - 1;
      if (next >= 0) { event.preventDefault(); items[next].focus(); }
    };
    document.addEventListener("pointerdown", closeOutside);
    document.addEventListener("keydown", onKey);
    menuRef.current?.querySelector<HTMLElement>('[role="menuitem"]:not(:disabled)')?.focus();
    return () => { document.removeEventListener("pointerdown", closeOutside); document.removeEventListener("keydown", onKey); };
  }, [expanded]);
  return <details {...props} ref={rootRef} open={expanded} className={["eaos-dropdown", `eaos-dropdown--${align}`, className].filter(Boolean).join(" ")}
    onToggle={(event) => { onToggle?.(event); setExpanded(event.currentTarget.open); }}>
    <summary ref={(node) => { triggerRef.current = node; }} aria-haspopup="menu" aria-expanded={expanded}
      onClick={(event) => { event.preventDefault(); setExpanded(value => !value); }}>{trigger}</summary>
    <div ref={menuRef} className="eaos-dropdown__content" role="menu" hidden={!expanded}>{children}</div>
  </details>;
}
export interface DropdownMenuItemProps extends ButtonHTMLAttributes<HTMLButtonElement> { destructive?: boolean; }
export function DropdownMenuItem({ destructive = false, className, onClick, ...props }: DropdownMenuItemProps) {
  return <button {...props} type={props.type ?? "button"} role="menuitem" data-typography-role="menu-item-label" data-variant={destructive ? "danger" : undefined}
    className={["eaos-dropdown__item", className].filter(Boolean).join(" ")} onClick={(event) => { onClick?.(event); if (!event.defaultPrevented) (event.currentTarget.closest("details") as HTMLDetailsElement | null)?.removeAttribute("open"); }} />;
}

interface TabsContextValue { value: string; onValueChange: (value: string) => void; orientation: "horizontal" | "vertical"; id: string; }
const TabsContext = React.createContext<TabsContextValue | null>(null);
export interface TabsProps extends HTMLAttributes<HTMLDivElement> { value: string; onValueChange: (value: string) => void; children: ReactNode; orientation?: "horizontal" | "vertical"; }
export function Tabs({ value, onValueChange, orientation = "horizontal", children, className, ...props }: TabsProps) {
  const id = useId();
  return <TabsContext.Provider value={{ value, onValueChange, orientation, id }}>
    <div {...props} className={["eaos-tabs", className].filter(Boolean).join(" ")} data-orientation={orientation}>{children}</div>
  </TabsContext.Provider>;
}
export interface TabsListProps extends HTMLAttributes<HTMLDivElement> { children: ReactNode; }
export function TabsList({ children, className, onKeyDown, ...props }: TabsListProps) {
  const context = React.useContext(TabsContext);
  const listRef = useRef<HTMLDivElement>(null);
  if (!context) throw new Error("TabsList must be used within Tabs.");
  const orientation = context.orientation;
  function handleKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    onKeyDown?.(event); if (event.defaultPrevented) return;
    const backward = orientation === "horizontal" ? "ArrowLeft" : "ArrowUp";
    const forward = orientation === "horizontal" ? "ArrowRight" : "ArrowDown";
    if (![backward, forward, "Home", "End"].includes(event.key)) return;
    const tabs = Array.from(listRef.current?.querySelectorAll<HTMLButtonElement>('[role="tab"]:not(:disabled)') ?? []);
    if (!tabs.length) return;
    const active = tabs.indexOf(document.activeElement as HTMLButtonElement);
    const next = event.key === "Home" ? 0 : event.key === "End" ? tabs.length - 1 : (active + (event.key === forward ? 1 : -1) + tabs.length) % tabs.length;
    event.preventDefault(); tabs[next].click(); tabs[next].focus();
  }
  return <div {...props} ref={listRef} role="tablist" aria-orientation={context.orientation} onKeyDown={handleKeyDown} className={["eaos-tabs__list", className].filter(Boolean).join(" ")}>{children}</div>;
}
export interface TabsTriggerProps extends ButtonHTMLAttributes<HTMLButtonElement> { value: string; }
export function TabsTrigger({ value, children, className, onClick, ...props }: TabsTriggerProps) {
  const context = React.useContext(TabsContext); if (!context) throw new Error("TabsTrigger must be used within Tabs.");
  const selected = context.value === value; const safe = encodeURIComponent(value);
  return <button {...props} type="button" role="tab" data-typography-role="tab-label" id={`${context.id}-tab-${safe}`} aria-selected={selected}
    aria-controls={`${context.id}-panel-${safe}`} tabIndex={selected ? 0 : -1}
    className={["eaos-tabs__trigger", className].filter(Boolean).join(" ")}
    onClick={(event) => { onClick?.(event); if (!event.defaultPrevented) context.onValueChange(value); }}>{children}</button>;
}
export interface TabsContentProps extends HTMLAttributes<HTMLDivElement> { value: string; forceMount?: boolean; }
export function TabsContent({ value, forceMount = false, children, className, ...props }: TabsContentProps) {
  const context = React.useContext(TabsContext); if (!context) throw new Error("TabsContent must be used within Tabs.");
  const safe = encodeURIComponent(value); const selected = context.value === value;
  if (!selected && !forceMount) return null;
  return <div {...props} role="tabpanel" id={`${context.id}-panel-${safe}`} aria-labelledby={`${context.id}-tab-${safe}`}
    hidden={!selected} tabIndex={0} className={["eaos-tabs__content", className].filter(Boolean).join(" ")}>{children}</div>;
}

interface AccordionContextValue { value: string | string[]; type: "single" | "multiple"; setValue: (value: string | string[]) => void; collapsible: boolean; id: string; }
const AccordionContext = React.createContext<AccordionContextValue | null>(null);
interface AccordionItemContextValue { open: boolean; triggerId: string; panelId: string; toggle: () => void; }
const AccordionItemContext = React.createContext<AccordionItemContextValue | null>(null);
export interface AccordionProps extends HTMLAttributes<HTMLDivElement> { type?: "single" | "multiple"; value?: string | string[]; defaultValue?: string | string[]; onValueChange?: (value: string | string[]) => void; collapsible?: boolean; children: ReactNode; }
export function Accordion({ type = "single", value, defaultValue, onValueChange, collapsible = true, children, className, ...props }: AccordionProps) {
  const [internal, setInternal] = useState<string | string[]>(defaultValue ?? (type === "single" ? "" : []));
  const rawCurrent = value ?? internal;
  const current: string | string[] = type === "multiple"
    ? (Array.isArray(rawCurrent) ? rawCurrent : rawCurrent ? [rawCurrent] : [])
    : (Array.isArray(rawCurrent) ? rawCurrent[0] ?? "" : rawCurrent);
  const id = useId();
  const setValue = (next: string | string[]) => { if (value === undefined) setInternal(next); onValueChange?.(next); };
  return <AccordionContext.Provider value={{ value: current, type, setValue, collapsible, id }}>
    <div {...props} className={["eaos-accordion", className].filter(Boolean).join(" ")} data-type={type}>{children}</div>
  </AccordionContext.Provider>;
}
export interface AccordionItemProps extends HTMLAttributes<HTMLDivElement> { value: string; children: ReactNode; }
export function AccordionItem({ value, children, className, ...props }: AccordionItemProps) {
  const context = React.useContext(AccordionContext); if (!context) throw new Error("AccordionItem must be used within Accordion.");
  const open = context.type === "single" ? context.value === value : (Array.isArray(context.value) ? context.value : context.value ? [context.value] : []).includes(value);
  const safe = encodeURIComponent(value); const triggerId = `${context.id}-trigger-${safe}`; const panelId = `${context.id}-content-${safe}`;
  const toggle = () => {
    if (context.type === "single") context.setValue(open ? (context.collapsible ? "" : value) : value);
    else context.setValue(open ? (Array.isArray(context.value) ? context.value : []).filter(item => item !== value) : [...(Array.isArray(context.value) ? context.value : []), value]);
  };
  return <AccordionItemContext.Provider value={{ open, triggerId, panelId, toggle }}>
    <div {...props} className={["eaos-accordion__item", className].filter(Boolean).join(" ")} data-value={value}>{children}</div>
  </AccordionItemContext.Provider>;
}
export interface AccordionTriggerProps extends ButtonHTMLAttributes<HTMLButtonElement> {}
export function AccordionTrigger({ children, className, type = "button", onClick, ...props }: AccordionTriggerProps) {
  const item = React.useContext(AccordionItemContext);
  return <button {...props} type={type} id={props.id ?? item?.triggerId} data-typography-role="menu-item-label" aria-expanded={item ? item.open : props["aria-expanded"]}
    aria-controls={item ? item.panelId : props["aria-controls"]}
    className={["eaos-accordion__trigger", className].filter(Boolean).join(" ")}
    onClick={(event) => { onClick?.(event); if (!event.defaultPrevented) item?.toggle(); }}>{children}</button>;
}
export interface AccordionContentProps extends HTMLAttributes<HTMLDivElement> {}
export function AccordionContent({ children, className, ...props }: AccordionContentProps) {
  const item = React.useContext(AccordionItemContext);
  return <div {...props} id={props.id ?? item?.panelId} role={item ? "region" : props.role} aria-labelledby={item ? item.triggerId : props["aria-labelledby"]}
    hidden={item ? !item.open : props.hidden} className={["eaos-accordion__content", className].filter(Boolean).join(" ")}>{children}</div>;
}
