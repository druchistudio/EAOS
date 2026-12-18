import { useEffect, useId, useMemo, useRef, useState, type ReactNode } from "react";
import { Button, DataTable, DatePicker, Input, Select, type DataTableColumn, type DataTableSortingState } from "@eaos/ui";
import { conciseRowActionLabel } from "@eaos/ui/layout";
import { NavigationMenu, type NavigationItem } from "@eaos/ui/navigation";
import { PaginationBar } from "@eaos/ui/pagination";
import { lockedOutcome } from "./authorization";
import { composeMenu, type MenuNode } from "./engine";
import {
  LIST_COMPACT_QUERY,
  LIST_PAGE_SIZES,
  alignmentFor,
  defaultPreference,
  displayName,
  filterVariantFor,
  formatFieldValue,
  resolveListPresentation,
  visibilityMap
} from "./listPresentation";
import type { ListViewPreference, RuntimeEntity, RuntimeMenu, RuntimeRecord } from "./types";

export function MenuEngine({
  menus,
  activeRoute,
  access,
  onOpen,
  onHome
}: {
  menus: readonly RuntimeMenu[];
  activeRoute?: string | null;
  access?: { permissions?: readonly string[]; entitlements?: readonly string[] };
  onOpen: (menu: RuntimeMenu) => void;
  onHome?: () => void;
}) {
  const tree = composeMenu(menus, access);
  const byId = new Map(menus.map((menu) => [menu.id, menu]));
  const items = tree.map(toNavigationItem);
  if (onHome && !items.some((item) => item.id === "dashboard")) {
    items.unshift({ id: "dashboard", label: "Dashboard", path: "dashboard", icon: <DashboardIcon />, order: -1 });
  }
  return (
    <NavigationMenu
      label="Application menu"
      className="runtime-menu eaos-navigation"
      activeId={activeRoute ?? (onHome ? "dashboard" : undefined)}
      groups={[{ id: "application", label: "Application", items }]}
      onSelect={(item) => {
        if (item.id === "dashboard") {
          onHome?.();
          return;
        }
        const menu = byId.get(item.id);
        if (menu) onOpen(menu);
      }}
    />
  );
}

function DashboardIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
      <path d="M4 10.5 12 4l8 6.5V20a1 1 0 0 1-1 1h-5v-6H10v6H5a1 1 0 0 1-1-1z" />
    </svg>
  );
}

function toNavigationItem(node: MenuNode): NavigationItem {
  return {
    id: node.menu.id,
    label: node.menu.label,
    path: node.menu.routeKey,
    iconName: node.menu.icon,
    order: node.menu.order,
    permission: node.menu.permission,
    entitlement: node.menu.entitlement,
    disabled: lockedOutcome(node.menu.accessOutcome),
    tooltip: node.menu.accessMessage,
    access: node.menu.accessOutcome ?? "Available",
    children: node.children.map((child) => toNavigationItem(child))
  };
}

export function ListViewEngine({
  entity,
  rows,
  total,
  page,
  pageSize,
  search,
  sort,
  direction,
  filters,
  selected,
  status,
  error,
  labels,
  presentation,
  preference,
  onSearch,
  onSort,
  onSortingChange,
  onFilter,
  onFilters,
  onPage,
  onPageSize,
  onToggle,
  onToggleAll,
  onSelected,
  onCreate,
  onOpen,
  onUse,
  onClone,
  onDelete,
  onGroupingChange,
  onPreferenceChange,
  onAction,
  heading = true,
  titleAction
}: {
  entity: RuntimeEntity;
  rows: readonly RuntimeRecord[];
  total: number;
  page: number;
  pageSize: number;
  search: string;
  sort: string;
  direction: string;
  filters: Record<string, string>;
  selected: readonly string[];
  status: "loading" | "ready" | "error";
  error?: string | null;
  labels?: Record<string, Record<string, string>>;
  presentation?: "table" | "cards";
  preference?: ListViewPreference;
  onSearch: (value: string) => void;
  onSort: (fieldId: string) => void;
  onSortingChange?: (sorts: { id: string; direction: "asc" | "desc" }[]) => void;
  onFilter: (fieldId: string, value: string) => void;
  onFilters?: (filters: Record<string, string>) => void;
  onPage: (page: number) => void;
  onPageSize?: (pageSize: number) => void;
  onToggle: (id: string) => void;
  onToggleAll: () => void;
  onSelected?: (ids: string[]) => void;
  onCreate?: () => void;
  onOpen: (action: "view" | "edit", row: RuntimeRecord) => void;
  onUse?: (row: RuntimeRecord) => void;
  onClone?: (row: RuntimeRecord) => void;
  onDelete?: (row: RuntimeRecord) => void;
  onGroupingChange?: (grouping: string[]) => void;
  onPreferenceChange?: (preference: ListViewPreference) => void;
  onAction: (actionId: string, rows: readonly RuntimeRecord[]) => void;
  /** SMP pages that already have a page title pass false. Runtime lists keep the title. */
  heading?: boolean;
  titleAction?: ReactNode;
}) {
  const meta = useMemo(() => resolveListPresentation(entity), [entity]);
  const [stored, setStored] = useState<ListViewPreference>(() => preference ?? defaultPreference(entity));
  const [pendingDelete, setPendingDelete] = useState<RuntimeRecord | null>(null);
  const compact = useCompactList(presentation);
  useEffect(() => {
    setStored(preference ?? defaultPreference(entity));
  }, [entity, preference]);
  const active = preference ?? stored;
  const sorting = active.sorts.length > 0
    ? active.sorts
    : sort
      ? [{ id: sort, direction: direction === "desc" ? "desc" as const : "asc" as const }]
      : [];
  const update = (next: ListViewPreference) => {
    if (!preference) setStored(next);
    onPreferenceChange?.(next);
  };
  const columns: DataTableColumn<RuntimeRecord>[] = meta.available.map((field) => ({
    id: field.id,
    header: field.label,
    accessor: (row) => formatFieldValue(field, row.values[field.id], labels?.[field.id]),
    enableSorting: field.sortable,
    enableFiltering: field.filterable,
    enableGrouping: meta.groupable.some((item) => item.id === field.id),
    filterVariant: filterVariantFor(field),
    filterOptions: field.options,
    align: alignmentFor(field),
    minWidth: 96,
    truncate: field.component === "text" || field.component === "multiline" || field.component === "lookup"
  }));
  const picking = Boolean(onUse);
  const pages = Math.max(1, Math.ceil(total / Math.max(pageSize, 1)));

  return (
    <section className="panel" data-engine="list" data-entity={entity.id} data-presentation={compact ? "cards" : "table"} data-list-implementation="eaos-list-view-engine">
      {heading && !compact ? (
        <h1 style={{ position: "absolute", width: 1, height: 1, padding: 0, margin: -1, overflow: "hidden", clip: "rect(0, 0, 0, 0)", whiteSpace: "nowrap", border: 0 }}>{entity.name}</h1>
      ) : null}
      {entity.notice ? <p className="notice">{entity.notice}</p> : null}
      {meta.issues.length > 0 ? <p className="notice error" role="alert">{meta.issues[0]}</p> : null}
      {compact ? (
        <CardList
          entity={entity}
          rows={rows}
          search={search}
          filters={filters}
          sorting={sorting}
          page={page}
          pages={pages}
          pageSize={pageSize}
          total={total}
          status={status}
          error={error}
          labels={labels}
          onSearch={onSearch}
          onFilter={onFilter}
          onFilters={onFilters}
          onPage={onPage}
          onPageSize={(size) => {
            update({ ...active, pageSize: size });
            onPageSize?.(size);
            onPage(1);
          }}
          onSortingChange={(next) => {
            update({ ...active, sorts: next });
            onSortingChange?.(next);
            if (!onSortingChange && next[0]) onSort(next[0].id);
          }}
          actionsFor={actionsFor}
          heading={heading}
          titleAction={titleAction}
          toolbar={<ListToolbarActions entity={entity} selected={selected} rows={rows} onCreate={onCreate} onAction={onAction} />}
        />
      ) : (
        <DataTable
          className="eaos-entity-list"
          label={entity.name}
          showTitle={heading}
          titleActions={titleAction}
          toolbarActions={<ListToolbarActions entity={entity} selected={selected} rows={rows} onCreate={onCreate} onAction={onAction} />}
          mode="server"
          density="compact"
          data={status === "ready" ? rows : []}
          columns={columns}
          getRowId={(row) => row.id}
          loading={status === "loading"}
          error={status === "error" ? { message: error ?? "The list could not be loaded." } : null}
          empty="No records yet."
          enableGlobalFilter={entity.list.search}
          globalFilter={search}
          onGlobalFilterChange={onSearch}
          enableMultiSort
          sorting={sorting}
          onSortingChange={(next: DataTableSortingState) => {
            const sorts = next.map((item) => ({ id: item.id, direction: item.direction }));
            update({ ...active, sorts });
            onSortingChange?.(sorts);
            if (!onSortingChange && sorts[0]) onSort(sorts[0].id);
          }}
          enableColumnFilters={entity.list.filter && !picking}
          columnFilters={filters}
          onColumnFiltersChange={(next) => emitFilters(filters, next, onFilter, onFilters)}
          enableColumnCustomization={!picking}
          columnVisibility={visibilityMap(active)}
          onColumnVisibilityChange={(visibility) => {
            const visibleColumns = active.columnOrder.filter((id) => visibility[id] !== false);
            update({ ...active, visibleColumns });
          }}
          columnOrder={active.columnOrder}
          onColumnOrderChange={(order) => update({ ...active, columnOrder: [...order] })}
          enableColumnResizing={!picking}
          columnSizing={active.columnWidths}
          onColumnSizingChange={(sizing) => update({ ...active, columnWidths: sizing })}
          enableGrouping={!picking && meta.groupable.length > 0}
          grouping={active.grouping}
          onGroupingChange={(next) => {
            update({ ...active, grouping: [...next] });
            onGroupingChange?.([...next]);
            onPage(1);
          }}
          onResetPreferences={() => {
            const defaults = defaultPreference(entity);
            update(defaults);
            onSortingChange?.(defaults.sorts);
            onGroupingChange?.([]);
            onPageSize?.(defaults.pageSize);
          }}
          pagination={{ page, pageSize }}
          onPaginationChange={(next) => {
            if (next.pageSize !== pageSize) {
              update({ ...active, pageSize: next.pageSize });
              onPageSize?.(next.pageSize);
            }
            if (next.page !== page) onPage(next.page);
          }}
          pageSizeOptions={picking ? [pageSize] : LIST_PAGE_SIZES}
          rowCount={total}
          enableRowSelection={!picking}
          selection={Object.fromEntries(selected.map((id) => [id, true]))}
          onSelectionChange={(next) => emitSelection(selected, next, onToggle, onToggleAll, onSelected)}
          getRowLabel={(_row, rowId) => `Select ${rowId}`}
          rowActions={(row) => <RowActionMenu actions={actionsFor(row)} />}
        />
      )}
      {pendingDelete ? (
        <div className="runtime-popup" role="dialog" aria-modal="true" aria-label="Delete">
          <div className="runtime-dialog-title">
            <h2>Delete</h2>
            <Button action="close" size="sm" aria-label="Close" title="Close" onClick={() => setPendingDelete(null)}>×</Button>
          </div>
          <p>Delete {displayName(entity, pendingDelete)}?</p>
          <div className="actions">
            <Button action="delete" onClick={() => { const row = pendingDelete; setPendingDelete(null); onDelete?.(row); }}>Delete</Button>
            <Button action="cancel" onClick={() => setPendingDelete(null)}>Cancel</Button>
          </div>
        </div>
      ) : null}
    </section>
  );

  function actionsFor(row: RuntimeRecord): RowAction[] {
    const actions: RowAction[] = [];
    if (entity.list.allowView && entity.list.rowActions.includes("view")) actions.push({ id: "view", label: "View", run: () => onOpen("view", row) });
    if (entity.list.allowEdit && entity.list.rowActions.includes("edit")) actions.push({ id: "edit", label: "Edit", run: () => onOpen("edit", row) });
    if (meta.allowClone && onClone && !picking) actions.push({ id: "clone", label: "Clone", run: () => onClone(row) });
    if (onUse) actions.push({ id: "choose", label: "Choose", run: () => onUse(row) });
    if (meta.allowDelete && onDelete && !picking) actions.push({ id: "delete", label: "Delete", run: () => setPendingDelete(row) });
    for (const action of entity.actions.filter((item) => item.placement === "row" && actionVisible(item.visibleWhen, row))) {
      actions.push({ id: action.id, label: action.label, run: () => onAction(action.id, [row]) });
    }
    return actions;
  }
}

function CardList({
  entity,
  rows,
  search,
  filters,
  sorting,
  page,
  pages,
  pageSize,
  total,
  status,
  error,
  labels,
  onSearch,
  onFilter,
  onFilters,
  onPage,
  onPageSize,
  onSortingChange,
  actionsFor,
  heading = true,
  titleAction,
  toolbar
}: {
  entity: RuntimeEntity;
  rows: readonly RuntimeRecord[];
  search: string;
  filters: Record<string, string>;
  sorting: { id: string; direction: "asc" | "desc" }[];
  page: number;
  pages: number;
  pageSize: number;
  total: number;
  status: "loading" | "ready" | "error";
  error?: string | null;
  labels?: Record<string, Record<string, string>>;
  onSearch: (value: string) => void;
  onFilter: (fieldId: string, value: string) => void;
  onFilters?: (filters: Record<string, string>) => void;
  onPage: (page: number) => void;
  onPageSize: (pageSize: number) => void;
  onSortingChange: (sorts: { id: string; direction: "asc" | "desc" }[]) => void;
  actionsFor: (row: RuntimeRecord) => RowAction[];
  heading?: boolean;
  titleAction?: ReactNode;
  toolbar?: ReactNode;
}) {
  const meta = resolveListPresentation(entity);
  const sortable = meta.available.filter((field) => field.sortable);
  const filterable = meta.available.filter((field) => field.filterable);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [draft, setDraft] = useState<Record<string, string>>({});
  const activeCount = Object.values(filters).filter((value) => value.trim() !== "").length;
  return (
    <div data-list-implementation="eaos-list-cards">
      <div className="eaos-card-toolbar">
        {heading ? <h2 className="eaos-card-title">{entity.name}</h2> : null}
        <div className="eaos-card-actions">
          {titleAction}
          {entity.list.search ? <label className="field">Search<Input aria-label="Search rows" value={search} onValueChange={onSearch} /></label> : null}
      {sortable.length > 0 ? (
        <label className="field">Sort
          <select
            aria-label="Sort"
            value={sorting[0]?.id ?? ""}
            onChange={(event) => {
              const id = event.target.value;
              if (!id) onSortingChange([]);
              else if (sorting[0]?.id === id) onSortingChange([{ id, direction: sorting[0].direction === "asc" ? "desc" : "asc" }]);
              else onSortingChange([{ id, direction: "asc" }]);
            }}
          >
            <option value="">Default</option>
            {sortable.map((field) => <option key={field.id} value={field.id}>{field.label}</option>)}
          </select>
        </label>
      ) : null}
          {entity.list.filter ? (
            <Button size="sm" variant="outline" aria-label={activeCount > 0 ? `Filters, ${activeCount} active` : "Filters"} onClick={() => { setDraft({ ...filters }); setFiltersOpen(true); }}>
              Filter{activeCount > 0 ? ` ${activeCount}` : ""}
            </Button>
          ) : null}
          {toolbar}
        </div>
      </div>
      {filtersOpen ? (
        <div className="runtime-popup" role="dialog" aria-modal="true" aria-label="Filters" onKeyDown={(event) => { if (event.key === "Escape") setFiltersOpen(false); }}>
          <div className="runtime-dialog-title">
            <h2>Filter</h2>
            <Button size="sm" variant="ghost" aria-label="Close" title="Close" onClick={() => setFiltersOpen(false)}>×</Button>
          </div>
          {filterable.map((field) => (
            <CardFilterField key={field.id} field={field} value={draft[field.id] ?? ""} onChange={(value) => setDraft((current) => ({ ...current, [field.id]: value }))} />
          ))}
          <div className="actions">
            <Button size="sm" onClick={() => { emitFilters(filters, draft, onFilter, onFilters); setFiltersOpen(false); }}>Apply</Button>
            <Button size="sm" variant="outline" onClick={() => setDraft({})}>Clear</Button>
            <Button size="sm" variant="outline" onClick={() => setFiltersOpen(false)}>Close</Button>
          </div>
        </div>
      ) : null}
      {status === "loading" ? <p role="status">Loading.</p> : null}
      {status === "error" ? <p className="notice error" role="alert">{error ?? "The list could not be loaded."}</p> : null}
      {status === "ready" && rows.length === 0 ? <p>No records yet.</p> : null}
      <div className="list-cards">
        {status === "ready" ? rows.map((row) => {
          const title = meta.primary ? formatFieldValue(meta.primary, row.values[meta.primary.id], labels?.[meta.primary.id]) : displayName(entity, row);
          return (
            <article key={row.id} className="list-card" data-record-id={row.id}>
              <div className="list-card-head">
                <h2>{title || "Untitled"}</h2>
                <RowActionMenu actions={actionsFor(row)} />
              </div>
              {meta.secondary.map((field) => {
                const text = formatFieldValue(field, row.values[field.id], labels?.[field.id]);
                return text ? <p key={field.id}>{text}</p> : null;
              })}
              {meta.value ? <p className="list-card-value">{formatFieldValue(meta.value, row.values[meta.value.id], labels?.[meta.value.id])}</p> : null}
              {meta.status.map((field) => {
                const text = formatFieldValue(field, row.values[field.id], labels?.[field.id]);
                return text ? <span key={field.id} className="list-badge">{text}</span> : null;
              })}
            </article>
          );
        }) : null}
      </div>
      <PaginationBar
        page={page}
        pageSize={pageSize}
        pageCount={Math.max(1, pages)}
        total={total}
        visibleCount={rows.length}
        pageSizeOptions={LIST_PAGE_SIZES}
        nextDisabled={page >= pages}
        onPaginationChange={(next) => {
          if (next.pageSize !== pageSize) onPageSize(next.pageSize);
          else onPage(next.page);
        }}
      />
    </div>
  );
}

const rowMenuEvent = "eaos-row-action-menu-open";

function RowActionMenu({ actions }: { actions: readonly RowAction[] }) {
  const menuId = useId();
  const rootRef = useRef<HTMLDivElement>(null);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    function onPeer(event: Event) {
      if ((event as CustomEvent<string>).detail !== menuId) setOpen(false);
    }
    document.addEventListener(rowMenuEvent, onPeer);
    return () => document.removeEventListener(rowMenuEvent, onPeer);
  }, [menuId]);

  useEffect(() => {
    if (!open) return;
    function onPointerDown(event: PointerEvent) {
      const target = event.target;
      if (target instanceof Node && rootRef.current?.contains(target)) return;
      setOpen(false);
    }
    function onKeyDown(event: KeyboardEvent) {
      if (event.key !== "Escape") return;
      event.stopPropagation();
      setOpen(false);
      rootRef.current?.querySelector<HTMLButtonElement>("[aria-haspopup='menu']")?.focus();
    }
    function onRoute() {
      setOpen(false);
    }
    document.addEventListener("pointerdown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);
    window.addEventListener("popstate", onRoute);
    document.dispatchEvent(new CustomEvent(rowMenuEvent, { detail: menuId }));
    return () => {
      document.removeEventListener("pointerdown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("popstate", onRoute);
    };
  }, [open, menuId]);

  useEffect(() => {
    if (actions.length === 0) setOpen(false);
  }, [actions]);

  if (actions.length === 0) return null;
  const icons = actions.filter((action) => action.id === "view" || action.id === "edit" || action.id === "delete");
  return (
    <div className="list-actions" ref={rootRef} onClick={(event) => event.stopPropagation()}>
      {icons.map((action) => (
        <Button key={action.id} size="sm" variant={action.id === "delete" ? "danger" : "ghost"} aria-label={action.id === "delete" ? "Delete record" : action.label} title={action.label} onClick={action.run}>{rowActionIcon(action.id)}</Button>
      ))}
      <Button variant="ghost" size="sm" aria-label="Actions" aria-haspopup="menu" aria-expanded={open} title="More actions" onClick={() => setOpen((current) => !current)}>{rowActionIcon("more")}</Button>
      {open ? (
        <div role="menu" className="list-menu">
          {actions.map((action) => (
            <Button key={action.id} variant={action.id === "delete" ? "danger" : action.id === "edit" || action.id === "view" ? "default" : "outline"} role="menuitem" aria-label={action.label} title={action.label} onClick={() => { setOpen(false); action.run(); }}>{conciseRowActionLabel(action.label)}</Button>
          ))}
        </div>
      ) : null}
    </div>
  );
}

function useCompactList(forced?: "table" | "cards"): boolean {
  const [compact, setCompact] = useState(false);
  useEffect(() => {
    if (forced || typeof window.matchMedia !== "function") return;
    const media = window.matchMedia(LIST_COMPACT_QUERY);
    const apply = () => setCompact(media.matches);
    apply();
    media.addEventListener?.("change", apply);
    return () => media.removeEventListener?.("change", apply);
  }, [forced]);
  if (forced === "cards") return true;
  if (forced === "table") return false;
  return compact;
}

function emitFilters(
  current: Record<string, string>,
  next: Record<string, string>,
  onFilter: (fieldId: string, value: string) => void,
  onFilters?: (filters: Record<string, string>) => void
) {
  if (onFilters) {
    onFilters(next);
    return;
  }
  for (const key of new Set([...Object.keys(current), ...Object.keys(next)])) {
    if ((current[key] ?? "") !== (next[key] ?? "")) onFilter(key, next[key] ?? "");
  }
}

function emitSelection(
  selected: readonly string[],
  next: Readonly<Record<string, boolean>>,
  onToggle: (id: string) => void,
  _onToggleAll: () => void,
  onSelected?: (ids: string[]) => void
) {
  const ids = Object.entries(next).filter(([, on]) => on).map(([id]) => id);
  if (onSelected) {
    onSelected(ids);
    return;
  }
  const current = new Set(selected);
  const upcoming = new Set(ids);
  for (const id of upcoming) if (!current.has(id)) onToggle(id);
  for (const id of current) if (!upcoming.has(id)) onToggle(id);
}

function ListToolbarActions({
  entity,
  selected,
  rows,
  onCreate,
  onAction
}: {
  entity: RuntimeEntity;
  selected: readonly string[];
  rows: readonly RuntimeRecord[];
  onCreate?: () => void;
  onAction: (actionId: string, rows: readonly RuntimeRecord[]) => void;
}) {
  const bulk = entity.list.bulkActions.filter((actionId) => !isArchiveAction(actionId, actionLabel(entity, actionId)));
  if (!entity.list.allowCreate && bulk.length === 0) return null;
  return (
    <>
      {entity.list.allowCreate && onCreate ? <Button onClick={onCreate}>Create</Button> : null}
      {bulk.map((actionId) => (
        <Button key={actionId} variant="outline" disabled={selected.length === 0} onClick={() => onAction(actionId, rows.filter((row) => selected.includes(row.id)))}>{actionLabel(entity, actionId)}</Button>
      ))}
    </>
  );
}

function CardFilterField({ field, value, onChange }: { field: RuntimeEntity["fields"][number]; value: string; onChange: (value: string) => void }) {
  const label = `Filter ${field.label}`;
  const variant = filterVariantFor(field);
  if (variant === "boolean" || variant === "select") {
    return (
      <label className="field">{field.label}
        <Select aria-label={label} value={value} onValueChange={onChange}>
          <option value="">Any</option>
          {(variant === "boolean" ? [{ value: "true", label: "Yes" }, { value: "false", label: "No" }] : field.options).map((option) => (
            <option key={option.value} value={option.value}>{option.label}</option>
          ))}
        </Select>
      </label>
    );
  }
  if (variant === "date") {
    return (
      <label className="field">{field.label}
        <DatePicker aria-label={label} value={value} onValueChange={onChange} />
      </label>
    );
  }
  return (
    <label className="field">{field.label}
      <Input aria-label={label} type={variant === "number" ? "number" : "text"} value={value} onValueChange={onChange} />
    </label>
  );
}

function isArchiveAction(actionId: string, label: string): boolean {
  return actionId.trim().toLowerCase() === "archive" || label.trim().toLowerCase() === "archive";
}

function rowActionIcon(id: string): ReactNode {
  const path = id === "view"
    ? "M2 12s4-6 10-6 10 6 10 6-4 6-10 6S2 12 2 12zM12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z"
    : id === "edit"
      ? "M4 20h4l10-10-4-4L4 16v4zM13 6l4 4"
      : id === "delete"
        ? "M4 7h16M9 7V5h6v2M7 7l1 12h8l1-12"
        : "M12 6h.01M12 12h.01M12 18h.01";
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d={path} />
    </svg>
  );
}

function actionLabel(entity: RuntimeEntity, actionId: string): string {
  return entity.actions.find((action) => action.id === actionId)?.label ?? actionId;
}

/** `field=value|field=value` means any clause may match. An empty rule stays visible. A malformed rule stays hidden. */
function actionVisible(rule: string | null | undefined, row: RuntimeRecord): boolean {
  const text = rule?.trim();
  if (!text) return true;
  return text.split("|").some((clause) => {
    const separator = clause.indexOf("=");
    if (separator <= 0) return false;
    const field = clause.slice(0, separator).trim();
    const expected = clause.slice(separator + 1).trim();
    return (row.values[field] ?? "") === expected;
  });
}

interface RowAction {
  id: string;
  label: string;
  run: () => void;
}
