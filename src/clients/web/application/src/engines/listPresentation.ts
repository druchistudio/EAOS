import type { ListSortPreference, ListViewPreference, RuntimeEntity, RuntimeField, RuntimeRecord } from "./types";

/** Same compact breakpoint as the application shell in `styles.css`. */
export const LIST_COMPACT_QUERY = "(max-width: 800px)";

export const LIST_PAGE_SIZES = [10, 25, 50, 100] as const;

const SUPPORTED_SCHEMA = 1;

export interface ListPresentation {
  schemaVersion: number;
  primary: RuntimeField | null;
  available: RuntimeField[];
  defaultVisible: string[];
  order: string[];
  secondary: RuntimeField[];
  status: RuntimeField[];
  value: RuntimeField | null;
  groupable: RuntimeField[];
  allowClone: boolean;
  allowDelete: boolean;
  issues: string[];
}

export function resolveListPresentation(entity: RuntimeEntity): ListPresentation {
  const issues: string[] = [];
  const version = entity.list.schemaVersion ?? 1;
  if (version !== SUPPORTED_SCHEMA) issues.push(`List presentation schema ${version} is not supported.`);
  const availableIds = entity.list.availableColumns && entity.list.availableColumns.length > 0
    ? entity.list.availableColumns
    : entity.list.columns;
  const available = resolveFields(entity, availableIds, "available column", issues);
  const defaultVisible = entity.list.columns.filter((id) => available.some((field) => field.id === id));
  for (const id of entity.list.columns) {
    if (!entity.fields.some((field) => field.id === id)) issues.push(`Default column '${id}' is not a field.`);
    else if (!available.some((field) => field.id === id)) issues.push(`Default column '${id}' is not an available column.`);
  }
  const primary = resolveOne(entity, entity.list.primaryField, issues) ?? available[0] ?? null;
  const secondaryIds = entity.list.mobileSecondary && entity.list.mobileSecondary.length > 0
    ? entity.list.mobileSecondary
    : defaultVisible.filter((id) => id !== primary?.id && id !== "status").slice(0, 2);
  const statusIds = entity.list.mobileStatus && entity.list.mobileStatus.length > 0
    ? entity.list.mobileStatus
    : defaultVisible.filter((id) => id === "status");
  const secondary = resolveFields(entity, secondaryIds, "mobile field", issues).slice(0, 2);
  const status = resolveFields(entity, statusIds, "status field", issues);
  const value = resolveOne(entity, entity.list.mobileValue, issues);
  const groupable = groupableFields(entity, available, issues);
  const order = [...defaultVisible, ...available.map((field) => field.id).filter((id) => !defaultVisible.includes(id))];
  return {
    schemaVersion: version,
    primary,
    available,
    defaultVisible,
    order,
    secondary,
    status,
    value,
    groupable,
    allowClone: entity.list.allowClone === true,
    allowDelete: entity.list.allowDelete === true,
    issues
  };
}

export function validateListPresentation(entity: RuntimeEntity): string[] {
  return resolveListPresentation(entity).issues;
}

export function defaultPreference(entity: RuntimeEntity): ListViewPreference {
  const presentation = resolveListPresentation(entity);
  const direction = entity.list.defaultDirection === "desc" ? "desc" : "asc";
  const sorts: ListSortPreference[] = entity.list.defaultSort && presentation.available.some((field) => field.id === entity.list.defaultSort)
    ? [{ id: entity.list.defaultSort, direction }]
    : [];
  return {
    schemaVersion: SUPPORTED_SCHEMA,
    visibleColumns: presentation.defaultVisible,
    columnOrder: presentation.order,
    columnWidths: {},
    sorts,
    grouping: [],
    pageSize: normalizePageSize(entity.list.pageSize)
  };
}

export function mergePreference(entity: RuntimeEntity, saved: ListViewPreference | null | undefined): ListViewPreference {
  const defaults = defaultPreference(entity);
  if (!saved) return defaults;
  const issues = preferenceIssues(entity, saved);
  if (issues.length > 0) return defaults;
  return {
    schemaVersion: SUPPORTED_SCHEMA,
    visibleColumns: saved.visibleColumns.length > 0 ? saved.visibleColumns : defaults.visibleColumns,
    columnOrder: saved.columnOrder.length > 0 ? saved.columnOrder : defaults.columnOrder,
    columnWidths: saved.columnWidths ?? {},
    sorts: saved.sorts ?? defaults.sorts,
    grouping: saved.grouping ?? [],
    pageSize: normalizePageSize(saved.pageSize || defaults.pageSize)
  };
}

export function preferenceIssues(entity: RuntimeEntity, preference: ListViewPreference): string[] {
  const presentation = resolveListPresentation(entity);
  const available = new Set(presentation.available.map((field) => field.id));
  const issues: string[] = [];
  if ((preference.schemaVersion ?? 1) !== SUPPORTED_SCHEMA) issues.push("Preference schema is not supported.");
  for (const id of [...preference.visibleColumns, ...preference.columnOrder, ...Object.keys(preference.columnWidths ?? {})]) {
    if (!available.has(id)) issues.push(`'${id}' is not an available column.`);
  }
  for (const sort of preference.sorts ?? []) {
    const field = entity.fields.find((item) => item.id === sort.id);
    if (!field?.sortable) issues.push(`'${sort.id}' cannot be sorted.`);
    if (sort.direction !== "asc" && sort.direction !== "desc") issues.push(`'${sort.id}' has an invalid sort direction.`);
  }
  for (const id of preference.grouping ?? []) {
    if (!presentation.groupable.some((field) => field.id === id)) issues.push(`'${id}' cannot group this list.`);
  }
  if (preference.pageSize < 1 || preference.pageSize > 100) issues.push("Page size must be from 1 to 100.");
  for (const width of Object.values(preference.columnWidths ?? {})) {
    if (width < 48 || width > 800) issues.push("Column width is outside the supported range.");
  }
  return issues;
}

export function visibilityMap(preference: ListViewPreference): Record<string, boolean> {
  const visible = new Set(preference.visibleColumns);
  const ids = new Set([...preference.columnOrder, ...preference.visibleColumns]);
  return Object.fromEntries([...ids].map((id) => [id, visible.has(id)]));
}

export function cloneValues(entity: RuntimeEntity, record: RuntimeRecord): Record<string, string> {
  const omit = new Set(["id", "version", ...(entity.list.cloneOmit ?? [])]);
  const values: Record<string, string> = {};
  for (const field of entity.fields) {
    if (omit.has(field.id) || field.createMode === "hidden" || field.readOnly) continue;
    const value = record.values[field.id];
    if (value == null || value.trim() === "") continue;
    values[field.id] = value;
  }
  return values;
}

export function displayName(entity: RuntimeEntity, record: RuntimeRecord): string {
  const presentation = resolveListPresentation(entity);
  const primary = presentation.primary ? record.values[presentation.primary.id] : null;
  return (primary && primary.trim()) || record.values.name || record.values.title || record.id;
}

export function alignmentFor(field: RuntimeField): "start" | "end" | "center" {
  if (field.component === "number" || field.component === "decimal") return "end";
  if (field.component === "boolean") return "center";
  return "start";
}

export function filterVariantFor(field: RuntimeField): "text" | "number" | "date" | "boolean" | "select" {
  if (field.component === "number" || field.component === "decimal") return "number";
  if (field.component === "date") return "date";
  if (field.component === "boolean") return "boolean";
  if (field.component === "select" || (field.id === "status" && field.options.length > 0)) return "select";
  return "text";
}

export function formatFieldValue(field: RuntimeField, value: string | null | undefined, labels?: Record<string, string>): string {
  if (value == null || value === "") return "";
  if (labels?.[value]) return labels[value];
  const option = field.options.find((item) => item.value === value);
  if (option) return option.label;
  if (field.component === "boolean") return value === "true" ? "Yes" : value === "false" ? "No" : value;
  return value;
}

const cloneQueue = new Map<string, Record<string, string>>();

export function stageClone(entityId: string, values: Record<string, string>): void {
  cloneQueue.set(entityId, values);
}

export function takeClone(entityId: string): Record<string, string> | null {
  const values = cloneQueue.get(entityId) ?? null;
  cloneQueue.delete(entityId);
  return values;
}

function resolveFields(entity: RuntimeEntity, ids: readonly string[], kind: string, issues: string[]): RuntimeField[] {
  return ids.flatMap((id) => {
    const field = entity.fields.find((item) => item.id === id);
    if (!field) {
      issues.push(`${kind} '${id}' is not a field.`);
      return [];
    }
    if (!knownComponent(field.component)) issues.push(`Field '${id}' uses unsupported component '${field.component}'.`);
    return [field];
  });
}

function resolveOne(entity: RuntimeEntity, id: string | null | undefined, issues: string[]): RuntimeField | null {
  if (!id) return null;
  const field = entity.fields.find((item) => item.id === id);
  if (!field) {
    issues.push(`Field '${id}' is not a field.`);
    return null;
  }
  if (!knownComponent(field.component)) issues.push(`Field '${id}' uses unsupported component '${field.component}'.`);
  return field;
}

function groupableFields(entity: RuntimeEntity, available: readonly RuntimeField[], issues: string[]): RuntimeField[] {
  const configured = entity.list.groupable ?? [];
  const source = configured.length > 0
    ? configured.flatMap((id) => {
        const field = available.find((item) => item.id === id) ?? entity.fields.find((item) => item.id === id);
        if (!field) {
          issues.push(`Grouping field '${id}' is not a field.`);
          return [];
        }
        if (!field.sortable) issues.push(`Grouping field '${id}' is not sortable.`);
        return field.sortable ? [field] : [];
      })
    : available.filter((field) => field.sortable);
  return source;
}

function knownComponent(component: string): boolean {
  return ["text", "multiline", "number", "decimal", "boolean", "select", "lookup", "barcode", "date"].includes(component);
}

function normalizePageSize(value: number): number {
  if (!value || value < 1 || value > 100) return 25;
  return value;
}
