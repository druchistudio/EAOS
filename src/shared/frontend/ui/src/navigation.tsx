import React, { createContext, useContext, useEffect, useId, useLayoutEffect, useRef, useState, type CSSProperties, type KeyboardEvent, type ReactNode } from "react";
import { createPortal } from "react-dom";

export type AdminShellNavigationPlacement = "sidebar" | "rail" | "horizontal";

/** Set by UniversalAdminShell so every NavigationMenu in the shell follows the active template. */
export const AdminShellPlacementContext = createContext<AdminShellNavigationPlacement>("sidebar");

/** Canonical navigation metadata. Layout and color stay outside this model. */
export interface NavigationItem {
  readonly id: string;
  readonly label: string;
  readonly path?: string | null;
  readonly description?: string | null;
  readonly icon?: ReactNode;
  readonly iconName?: string | null;
  readonly badge?: string | null;
  readonly tooltip?: string | null;
  readonly order?: number;
  readonly visible?: boolean;
  readonly permission?: string | null;
  readonly entitlement?: string | null;
  readonly disabled?: boolean;
  readonly external?: boolean;
  readonly active?: boolean;
  readonly match?: "exact" | "prefix";
  readonly access?: string | null;
  readonly children?: readonly NavigationItem[];
}

export interface NavigationGroup {
  readonly id: string;
  readonly label: string;
  readonly items: readonly NavigationItem[];
}

export interface NavigationAccess {
  readonly permissions?: readonly string[];
  readonly entitlements?: readonly string[];
}

export function navigationItemActive(item: Pick<NavigationItem, "active" | "path" | "match">, currentPath: string | null | undefined): boolean {
  if (item.active) return true;
  if (!item.path || !currentPath) return false;
  if (item.match === "exact") return currentPath === item.path;
  return currentPath === item.path || currentPath.startsWith(`${item.path}/`);
}

export function filterNavigation(groups: readonly NavigationGroup[], access?: NavigationAccess): NavigationGroup[] {
  const keep = (item: NavigationItem): NavigationItem | null => {
    if (item.visible === false) return null;
    if (item.disabled) return { ...item, children: item.children?.flatMap((child) => { const next = keep(child); return next ? [next] : []; }) };
    if (access?.permissions && item.permission && !access.permissions.includes(item.permission)) return null;
    if (access?.entitlements && item.entitlement && !access.entitlements.includes(item.entitlement)) return null;
    const children = item.children?.flatMap((child) => { const next = keep(child); return next ? [next] : []; });
    if (!item.path && children && children.length === 0 && item.children && item.children.length > 0) return null;
    return { ...item, children };
  };
  return groups.flatMap((group) => {
    const items = group.items.flatMap((item) => { const next = keep(item); return next ? [next] : []; });
    return items.length > 0 ? [{ ...group, items }] : [];
  });
}

function orderedItems(items: readonly NavigationItem[]): NavigationItem[] {
  return items
    .map((item, index) => ({ item, index }))
    .sort((left, right) => (left.item.order ?? left.index) - (right.item.order ?? right.index) || left.index - right.index)
    .map(({ item }) => ({ ...item, children: item.children ? orderedItems(item.children) : undefined }));
}

function itemTitle(item: NavigationItem, showLabels: boolean) {
  if (!showLabels) return item.tooltip ?? item.label;
  return item.tooltip ?? item.description ?? undefined;
}

function moveMenuFocus(event: KeyboardEvent<HTMLElement>) {
  const horizontal = event.currentTarget.getAttribute("data-orientation") === "horizontal";
  const nextKey = horizontal ? "ArrowRight" : "ArrowDown";
  const previousKey = horizontal ? "ArrowLeft" : "ArrowUp";
  const key = event.key;
  if (key !== nextKey && key !== previousKey && key !== "Home" && key !== "End") return;
  const buttons = Array.from(event.currentTarget.querySelectorAll<HTMLButtonElement>("button")).filter((button) => !button.disabled && button.closest("[hidden]") === null);
  if (buttons.length === 0) return;
  const index = buttons.findIndex((button) => button === document.activeElement);
  event.preventDefault();
  const next = key === "Home" ? 0 : key === "End" ? buttons.length - 1 : key === nextKey ? (index < 0 ? 0 : (index + 1) % buttons.length) : index <= 0 ? buttons.length - 1 : index - 1;
  buttons[next]?.focus();
}

function expandableIds(items: readonly NavigationItem[]): string[] {
  return items.flatMap((item) => {
    const children = item.children ?? [];
    return children.length > 0 ? [item.id, ...expandableIds(children)] : [];
  });
}

/** Registered runtime icon names. The disclosure arrow is a separate control and is not an icon. */
const NAVIGATION_ICON_PATHS: Record<string, string> = {
  "product-catalogue": "M21 8l-9-5-9 5 9 5 9-5zM3 8v8l9 5 9-5V8M12 13v8",
  inventory: "M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM13 13h7v7h-7z",
  purchase: "M6 6h15l-1.5 9h-12L6 6zM6 6 5 3H2M9 20a1.2 1.2 0 1 0 0-2.4A1.2 1.2 0 0 0 9 20zM18 20a1.2 1.2 0 1 0 0-2.4 1.2 1.2 0 0 0 0 2.4z",
  sales: "M7 3h10v18l-2.5-1.6L12 21l-2.5-1.6L7 21V3zM9 8h6M9 12h6",
  accounts: "M4 19V5M4 19h16M8 16v-5M12 16V8M16 16v-3",
  "academic-structure": "M3 7l9-4 9 4-9 4-9-4zM6 10v5c0 2 2.7 3.5 6 3.5S18 17 18 15v-5",
  "warehouse-management": "M3 10 12 4l9 6v10H3V10zM9 20v-6h6v6",
  box: "M21 8l-9-5-9 5 9 5 9-5zM3 8v8l9 5 9-5V8"
};

function navigationIcon(item: NavigationItem): ReactNode {
  if (item.icon) return item.icon;
  const name = item.iconName?.trim();
  if (!name) return null;
  return (
    <svg className="eaos-nav-icon" data-navigation-icon={name} width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round" strokeLinecap="round">
      <path d={NAVIGATION_ICON_PATHS[name] ?? "M5 5h14v14H5z"} />
    </svg>
  );
}

function FilledArrow({ direction }: { direction: "right" | "down" }) {
  return (
    <svg className="eaos-nav-arrow" data-direction={direction} width="12" height="12" viewBox="0 0 12 12" aria-hidden="true">
      {direction === "down" ? <path d="M1.5 3.5h9L6 9.5z" fill="currentColor" /> : <path d="M3.5 1.5v9L9.5 6z" fill="currentColor" />}
    </svg>
  );
}

function groupDomId(baseId: string, label: string) {
  const slug = label.trim().toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "") || "group";
  return `${baseId}-${slug}`;
}

function itemIsCurrent(item: NavigationItem, activeId: string | null | undefined, currentPath: string | null | undefined): boolean {
  if (item.id === activeId || item.active === true || navigationItemActive(item, currentPath) || item.path === activeId) return true;
  return (item.children ?? []).some((child) => itemIsCurrent(child, activeId, currentPath));
}

function menuSurface(anchor: HTMLElement | null): CSSProperties {
  const shell = anchor?.closest<HTMLElement>(".eaos-admin-shell");
  if (!shell || typeof getComputedStyle !== "function") return {};
  const source = getComputedStyle(shell);
  const style: Record<string, string> = {};
  for (const name of ["--shell-sidebar-bg", "--shell-sidebar-fg", "--shell-sidebar-muted", "--shell-sidebar-selected-bg", "--shell-sidebar-selected-fg"]) {
    const value = source.getPropertyValue(name).trim();
    if (value) style[name] = value;
  }
  if (anchor) {
    const fontFamily = getComputedStyle(anchor).fontFamily;
    if (fontFamily) style.fontFamily = fontFamily;
  }
  return style;
}

function NavOverlay({
  anchor,
  nested,
  id,
  label,
  autoFocus,
  onKeyDown,
  children
}: {
  anchor: HTMLElement | null;
  nested: boolean;
  id: string;
  label: string;
  autoFocus: boolean;
  onKeyDown: (event: KeyboardEvent<HTMLDivElement>) => void;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const [box, setBox] = useState<{ top: number; left: number; width: number; maxHeight: number } | null>(null);
  useLayoutEffect(() => {
    const resolved = anchor ?? document.querySelector<HTMLElement>(`[aria-controls="${typeof CSS !== "undefined" && CSS.escape ? CSS.escape(id) : id}"]`);
    if (!resolved) return;
    const trigger: HTMLElement = resolved;
    function place() {
      const menu = ref.current;
      if (!menu) return;
      const rect = trigger.getBoundingClientRect();
      const margin = 8;
      const width = Math.min(280, Math.max(160, window.innerWidth - margin * 2));
      let left = nested ? rect.right + 4 : rect.left;
      let top = nested ? rect.top : rect.bottom + 4;
      if (left + width > window.innerWidth - margin) {
        left = nested ? rect.left - width - 4 : window.innerWidth - margin - width;
      }
      if (left < margin) left = margin;
      let available = window.innerHeight - top - margin;
      if (!nested && available < 160 && rect.top - margin > available) {
        available = rect.top - margin - 4;
        top = Math.max(margin, rect.top - 4 - available);
      }
      const maxHeight = Math.max(120, Math.min(360, available));
      setBox({ top, left, width, maxHeight });
    }
    place();
    window.addEventListener("resize", place);
    window.addEventListener("scroll", place, true);
    return () => {
      window.removeEventListener("resize", place);
      window.removeEventListener("scroll", place, true);
    };
  }, [anchor, nested, id]);
  useLayoutEffect(() => {
    if (!autoFocus) return;
    ref.current?.querySelector<HTMLButtonElement>("button:not([disabled])")?.focus();
  }, [autoFocus, id]);
  const surface = menuSurface(anchor);
  return createPortal(
    <div
      ref={ref}
      id={id}
      className="eaos-nav-overlay"
      role="navigation"
      aria-label={label}
      data-nav-overlay="true"
      style={box ? { ...surface, top: box.top, left: box.left, width: box.width, maxHeight: box.maxHeight } : { ...surface, top: 0, left: 0, visibility: "hidden" }}
      onKeyDown={onKeyDown}
    >
      {children}
    </div>,
    document.body
  );
}

function HorizontalNavigation({
  groups,
  accordion,
  activeId,
  currentPath,
  showLabels,
  label,
  className,
  prefix,
  onSelect
}: {
  groups: readonly NavigationGroup[];
  accordion: boolean;
  activeId?: string | null;
  currentPath?: string | null;
  showLabels: boolean;
  label: string;
  className?: string;
  prefix?: ReactNode;
  onSelect: (item: NavigationItem) => void;
}) {
  const baseId = useId();
  const rootRef = useRef<HTMLElement>(null);
  const triggers = useRef(new Map<string, HTMLButtonElement>());
  const [openId, setOpenId] = useState<string | null>(null);
  const [nested, setNested] = useState<readonly string[]>([]);
  const [focusId, setFocusId] = useState<string | null>(null);
  useEffect(() => {
    setOpenId(null);
    setNested([]);
    setFocusId(null);
  }, [currentPath]);
  useEffect(() => {
    if (!openId) return;
    const menuId = openId;
    function onPointer(event: PointerEvent) {
      const target = event.target;
      if (!(target instanceof Node)) return;
      if (rootRef.current?.contains(target)) return;
      if (target instanceof Element && target.closest(".eaos-nav-overlay")) return;
      setOpenId(null);
      setNested([]);
      setFocusId(null);
    }
    function onKey(event: globalThis.KeyboardEvent) {
      if (event.key !== "Escape") return;
      const trigger = triggers.current.get(menuId);
      setOpenId(null);
      setNested([]);
      setFocusId(null);
      trigger?.focus();
    }
    document.addEventListener("pointerdown", onPointer);
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("pointerdown", onPointer);
      document.removeEventListener("keydown", onKey);
    };
  }, [openId]);

  function closeAll() {
    setOpenId(null);
    setNested([]);
    setFocusId(null);
  }

  function selectLeaf(item: NavigationItem) {
    if (item.disabled) return;
    onSelect(item);
    closeAll();
  }

  function toggleTop(id: string, focusMenu: boolean) {
    const next = openId === id ? null : id;
    setNested([]);
    setOpenId(next);
    setFocusId(next && focusMenu ? `${baseId}-${next}` : null);
  }

  function toggleNested(id: string, depth: number, focusMenu: boolean) {
    const closing = nested[depth] === id;
    setNested(closing ? nested.slice(0, depth) : [...nested.slice(0, depth), id]);
    setFocusId(!closing && focusMenu ? `${baseId}-nested-${id}` : null);
  }

  function onBarKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.key === "ArrowDown") {
      const trigger = (event.target as HTMLElement).closest<HTMLButtonElement>("[data-nav-trigger='parent']");
      const id = trigger?.getAttribute("data-nav-id");
      if (trigger && id) {
        event.preventDefault();
        event.stopPropagation();
        if (openId !== id) toggleTop(id, true);
        else document.getElementById(`${baseId}-${id}`)?.querySelector<HTMLButtonElement>("button:not([disabled])")?.focus();
        return;
      }
    }
    moveMenuFocus(event);
  }

  function onOverlayKeyDown(event: KeyboardEvent<HTMLDivElement>, depth: number, parentId: string) {
    const key = event.key;
    if (key !== "ArrowDown" && key !== "ArrowUp" && key !== "Home" && key !== "End" && key !== "ArrowLeft" && key !== "ArrowRight" && key !== "Escape") return;
    if (key === "ArrowRight") {
      const button = event.target;
      if (!(button instanceof HTMLButtonElement) || button.getAttribute("data-nav-trigger") !== "parent") return;
      const id = button.getAttribute("data-nav-id");
      if (!id) return;
      event.preventDefault();
      event.stopPropagation();
      toggleNested(id, depth, true);
      return;
    }
    if (key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      const topId = openId;
      setOpenId(null);
      setNested([]);
      setFocusId(null);
      if (topId) triggers.current.get(topId)?.focus();
      return;
    }
    if (key === "ArrowLeft") {
      event.preventDefault();
      event.stopPropagation();
      if (depth > 0) setNested((current) => current.slice(0, depth - 1));
      else {
        setOpenId(null);
        setNested([]);
      }
      setFocusId(null);
      triggers.current.get(parentId)?.focus();
      return;
    }
    const buttons = Array.from(event.currentTarget.querySelectorAll<HTMLButtonElement>(":scope > button")).filter((button) => !button.disabled);
    if (buttons.length === 0) return;
    const index = buttons.findIndex((button) => button === document.activeElement);
    event.preventDefault();
    const next = key === "Home" ? 0 : key === "End" ? buttons.length - 1 : key === "ArrowDown" ? (index < 0 ? 0 : (index + 1) % buttons.length) : index <= 0 ? buttons.length - 1 : index - 1;
    buttons[next]?.focus();
  }

  function renderItems(items: readonly NavigationItem[], depth: number, parentId: string) {
    return items.map((item) => {
      const children = item.children ?? [];
      const parent = children.length > 0;
      const open = nested[depth] === item.id;
      const selected = itemIsCurrent(item, activeId, currentPath);
      const itemId = `${baseId}-nested-${item.id}`;
      return (
        <React.Fragment key={item.id}>
          <button
            type="button"
            className={selected ? "active" : ""}
            data-nav-id={item.id}
            data-nav-trigger={parent ? "parent" : "leaf"}
            aria-current={selected && !parent ? "page" : undefined}
            aria-expanded={parent ? open : undefined}
            aria-haspopup={parent ? "menu" : undefined}
            aria-controls={parent ? itemId : undefined}
            aria-label={item.label}
            title={itemTitle(item, showLabels)}
            disabled={item.disabled}
            ref={(node) => {
              if (node) triggers.current.set(item.id, node);
              else triggers.current.delete(item.id);
            }}
            onClick={() => {
              if (parent) toggleNested(item.id, depth, false);
              else selectLeaf(item);
            }}
          >
            {navigationIcon(item)}
            {showLabels ? item.label : null}
            {item.badge ? <span className="eaos-nav-badge">{item.badge}</span> : null}
            {parent ? <svg className="nav-chevron" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M6 3l5 5-5 5" fill="none" stroke="currentColor" strokeWidth="1.5" /></svg> : null}
          </button>
          {parent && open ? (
            <NavOverlay
              anchor={triggers.current.get(item.id) ?? null}
              nested
              id={itemId}
              label={item.label}
              autoFocus={focusId === itemId}
              onKeyDown={(event) => onOverlayKeyDown(event, depth + 1, item.id)}
            >
              {renderItems(children, depth + 1, item.id)}
            </NavOverlay>
          ) : null}
        </React.Fragment>
      );
    });
  }

  const topEntries: ReadonlyArray<{
    id: string;
    label: string;
    items: readonly NavigationItem[];
    current: boolean;
    leaf: boolean;
    item?: NavigationItem;
  }> = accordion
    ? groups.map((group) => ({
      id: group.id,
      label: group.label,
      items: group.items,
      current: group.items.some((item) => itemIsCurrent(item, activeId, currentPath)),
      leaf: false
    }))
    : groups.flatMap((group) => group.items.map((item) => ({
      id: item.id,
      label: item.label,
      items: item.children ?? [],
      current: itemIsCurrent(item, activeId, currentPath),
      leaf: (item.children ?? []).length === 0,
      item
    })));

  return (
    <nav
      ref={rootRef}
      className={className ?? "eaos-navigation"}
      aria-label={label}
      data-engine="menu"
      data-renderer="eaos-navigation"
      data-orientation="horizontal"
      onKeyDown={onBarKeyDown}
    >
      {prefix}
      {topEntries.map((entry) => {
        const leaf = "leaf" in entry && entry.leaf === true;
        const open = openId === entry.id;
        const panelId = `${baseId}-${entry.id}`;
        return (
          <React.Fragment key={entry.id}>
            <button
              type="button"
              className={`nav-group${open ? " is-expanded" : ""}${entry.current ? " active" : ""}`}
              data-nav-id={entry.id}
              data-nav-trigger={leaf ? "leaf" : "parent"}
              aria-expanded={leaf ? undefined : open}
              aria-haspopup={leaf ? undefined : "menu"}
              aria-controls={leaf ? undefined : panelId}
              aria-current={leaf && entry.current ? "page" : undefined}
              ref={(node) => {
                if (node) triggers.current.set(entry.id, node);
                else triggers.current.delete(entry.id);
              }}
              onClick={() => {
                if (leaf && entry.item) selectLeaf(entry.item);
                else toggleTop(entry.id, false);
              }}
            >
              <span className="nav-label">{entry.label}</span>
              {leaf ? null : <svg className="nav-chevron" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M6 3l5 5-5 5" fill="none" stroke="currentColor" strokeWidth="1.5" /></svg>}
            </button>
            {!leaf && open ? (
              <NavOverlay
                anchor={triggers.current.get(entry.id) ?? null}
                nested={false}
                id={panelId}
                label={entry.label}
                autoFocus={focusId === panelId}
                onKeyDown={(event) => onOverlayKeyDown(event, 0, entry.id)}
              >
                {renderItems(entry.items, 0, entry.id)}
              </NavOverlay>
            ) : null}
          </React.Fragment>
        );
      })}
    </nav>
  );
}

export function NavigationMenu({
  groups,
  activeId,
  currentPath,
  accordion = false,
  showLabels: showLabelsProp,
  forceExpanded = false,
  orientation: orientationProp,
  label = "Application menu",
  className,
  prefix,
  onSelect
}: {
  groups: readonly NavigationGroup[];
  activeId?: string | null;
  currentPath?: string | null;
  accordion?: boolean;
  showLabels?: boolean;
  forceExpanded?: boolean;
  orientation?: "vertical" | "horizontal";
  label?: string;
  className?: string;
  prefix?: ReactNode;
  onSelect: (item: NavigationItem) => void;
}) {
  const placement = useContext(AdminShellPlacementContext);
  const showLabels = showLabelsProp ?? placement !== "rail";
  const orientation = orientationProp ?? (placement === "horizontal" ? "horizontal" : "vertical");
  const baseId = useId();
  const ordered = groups.map((group) => ({ ...group, items: orderedItems(group.items) }));
  const activeGroup = ordered.find((group) => group.items.some((item) => item.id === activeId || item.active || navigationItemActive(item, currentPath)))?.id ?? ordered[0]?.id ?? null;
  const [openGroup, setOpenGroup] = useState<string | null>(accordion ? activeGroup : null);
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const expandableKey = ordered.flatMap((group) => expandableIds(group.items)).join("\0");
  useEffect(() => {
    if (accordion && activeGroup) setOpenGroup(activeGroup);
  }, [accordion, activeGroup]);
  useEffect(() => {
    const known = expandableKey.length > 0 ? expandableKey.split("\0") : [];
    setExpandedId((current) => current && known.includes(current) ? current : null);
  }, [expandableKey]);

  function toggleExpanded(id: string) {
    setExpandedId((current) => current === id ? null : id);
  }

  if (orientation === "horizontal") {
    return (
      <HorizontalNavigation
        groups={ordered}
        accordion={accordion}
        activeId={activeId}
        currentPath={currentPath}
        showLabels={showLabels}
        label={label}
        className={className}
        prefix={prefix}
        onSelect={onSelect}
      />
    );
  }

  if (!accordion) {
    return (
      <nav className={className ?? "runtime-menu eaos-navigation"} aria-label={label} data-engine="menu" data-renderer="eaos-navigation" data-orientation={orientation} onKeyDown={moveMenuFocus}>
        {prefix}
        {ordered.map((group) => (
          <div key={group.id}>
            {group.items.map((item) => (
              <TreeItem key={item.id} item={item} activeId={activeId} currentPath={currentPath} showLabels={showLabels} expandedId={expandedId} idBase={baseId} onToggle={toggleExpanded} onSelect={onSelect} />
            ))}
          </div>
        ))}
      </nav>
    );
  }

  return (
    <div className={className ?? "eaos-navigation"} data-engine="menu" data-renderer="eaos-navigation" data-orientation={orientation} onKeyDown={moveMenuFocus}>
      {prefix}
      {ordered.map((group) => {
        const expanded = forceExpanded || openGroup === group.id;
        const panelId = groupDomId(baseId, group.label);
        return (
          <div key={group.id}>
            {!forceExpanded ? (
              <button
                type="button"
                className={`nav-group${expanded ? " is-expanded" : ""}`}
                aria-expanded={expanded}
                aria-controls={panelId}
                onClick={() => setOpenGroup((current) => current === group.id ? null : group.id)}
              >
                <span className="nav-label">{group.label}</span>
                <svg className="nav-chevron" width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M6 3l5 5-5 5" fill="none" stroke="currentColor" strokeWidth="1.5" /></svg>
              </button>
            ) : null}
            <nav id={panelId} aria-label={group.label} hidden={!expanded}>
              {group.items.map((item) => {
                const selected = item.id === activeId || item.active === true || navigationItemActive(item, currentPath);
                return (
                  <button
                    key={item.id}
                    type="button"
                    className={selected ? "active" : ""}
                    aria-label={item.label}
                    aria-current={selected ? "page" : undefined}
                    title={itemTitle(item, showLabels)}
                    disabled={item.disabled}
                    data-icon={item.iconName ?? ""}
                    data-external={item.external ? "true" : undefined}
                    onClick={() => { if (!item.disabled) onSelect(item); }}
                  >
                    {navigationIcon(item)}
                    {showLabels ? item.label : null}
                    {item.badge ? <span className="eaos-nav-badge">{item.badge}</span> : null}
                  </button>
                );
              })}
            </nav>
          </div>
        );
      })}
    </div>
  );
}

function TreeItem({
  item,
  activeId,
  currentPath,
  showLabels,
  expandedId,
  idBase,
  onToggle,
  onSelect
}: {
  item: NavigationItem;
  activeId?: string | null;
  currentPath?: string | null;
  showLabels: boolean;
  expandedId: string | null;
  idBase: string;
  onToggle: (id: string) => void;
  onSelect: (item: NavigationItem) => void;
}) {
  const selected = item.id === activeId || item.active === true || navigationItemActive(item, currentPath) || item.path === activeId;
  const children = item.children ?? [];
  const expandable = children.length > 0;
  const expanded = expandable && expandedId === item.id;
  const panelId = `${idBase}-${item.id}`;
  const labelToggles = expandable && !item.path;
  return (
    <div>
      <div className="eaos-nav-node">
        {expandable ? (
          <button
            type="button"
            className="eaos-nav-disclosure"
            aria-expanded={expanded}
            aria-controls={panelId}
            aria-label={`${expanded ? "Collapse" : "Expand"} ${item.label}`}
            onClick={() => onToggle(item.id)}
          >
            <FilledArrow direction={expanded ? "down" : "right"} />
          </button>
        ) : showLabels ? (
          <span className="eaos-nav-disclosure eaos-nav-disclosure-spacer" aria-hidden="true" />
        ) : null}
        <button
          type="button"
          className={`${selected ? "active" : ""}${labelToggles ? " runtime-group" : ""}`}
          aria-current={selected ? "page" : undefined}
          data-icon={item.iconName ?? ""}
          data-access={item.access ?? "Available"}
          data-external={item.external ? "true" : undefined}
          disabled={item.disabled}
          aria-label={showLabels ? undefined : item.label}
          title={itemTitle(item, showLabels)}
          onClick={() => {
            if (labelToggles) {
              onToggle(item.id);
              return;
            }
            if (!item.disabled) onSelect(item);
          }}
        >
          {navigationIcon(item)}
          {showLabels ? item.label : null}
          {item.badge ? <span className="eaos-nav-badge">{item.badge}</span> : null}
        </button>
      </div>
      {expandable ? (
        <div className="runtime-children" id={panelId} hidden={!expanded}>
          {children.map((child) => (
            <TreeItem key={child.id} item={child} activeId={activeId} currentPath={currentPath} showLabels={showLabels} expandedId={expandedId} idBase={idBase} onToggle={onToggle} onSelect={onSelect} />
          ))}
        </div>
      ) : null}
    </div>
  );
}
