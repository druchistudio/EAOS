import type { DetailRow, FormMode, RuntimeEntity, RuntimeField, RuntimeMenu, RuntimeRecord } from "./types";

export interface MenuNode {
  menu: RuntimeMenu;
  children: MenuNode[];
}

export function composeMenu(menus: readonly RuntimeMenu[], access?: { permissions?: readonly string[]; entitlements?: readonly string[] }): MenuNode[] {
  const allowed = menus.filter((menu) => menu.accessOutcome === "UpgradeRequired" || menu.accessOutcome === "FeatureDisabled" || allow(menu.permission, menu.entitlement, access));
  const build = (parentId: string | null): MenuNode[] => allowed
    .filter((menu) => (menu.parentId ?? null) === parentId)
    .sort((left, right) => left.order - right.order || left.label.localeCompare(right.label))
    .map((menu) => ({ menu, children: build(menu.id) }))
    .filter((node) => node.menu.routeKey || node.children.length > 0);
  return build(null);
}

export function allow(permission: string | null | undefined, entitlement: string | null | undefined, access?: { permissions?: readonly string[]; entitlements?: readonly string[] }): boolean {
  if (!access) return true;
  if (permission && access.permissions && !access.permissions.includes(permission)) return false;
  if (entitlement && access.entitlements && !access.entitlements.includes(entitlement)) return false;
  return true;
}

export function listColumns(entity: RuntimeEntity): RuntimeField[] {
  return entity.list.columns.flatMap((id) => {
    const field = entity.fields.find((item) => item.id === id);
    return field ? [field] : [];
  });
}

export function fieldMode(field: RuntimeField, mode: FormMode): "editable" | "readonly" | "hidden" {
  const selected = mode === "create" ? field.createMode : mode === "edit" ? field.editMode : field.viewMode;
  if (mode === "view" && selected !== "hidden") return "readonly";
  return selected;
}

export function conditionMatches(condition: string | null | undefined, values: Record<string, string>): boolean {
  if (!condition) return true;
  const match = /^([A-Za-z][A-Za-z0-9]*)(=|!=)([^&]+)$/.exec(condition);
  if (!match) return false;
  const actual = values[match[1]] ?? "";
  return match[2] === "=" ? actual === match[3] : actual !== match[3];
}

export function blankValues(entity: RuntimeEntity, defaults?: Record<string, string>): Record<string, string> {
  const values: Record<string, string> = {};
  for (const field of entity.fields) values[field.id] = defaults?.[field.id] ?? field.defaultValue ?? "";
  return values;
}

export function valuesFrom(record: RuntimeRecord | null, entity: RuntimeEntity, defaults?: Record<string, string>): Record<string, string> {
  const values = blankValues(entity, defaults);
  if (!record) return values;
  for (const field of entity.fields) {
    const value = record.values[field.id];
    if (value != null) values[field.id] = value;
  }
  if (record.version) values.version = String(record.version);
  return values;
}

export function detailsFrom(record: RuntimeRecord | null, entity: RuntimeEntity): Record<string, DetailRow[]> {
  const details: Record<string, DetailRow[]> = {};
  for (const detail of entity.details) details[detail.id] = (record?.details[detail.id] ?? []).map(toDetail);
  return details;
}

function toDetail(record: RuntimeRecord): DetailRow {
  const details: Record<string, DetailRow[]> = {};
  for (const [key, rows] of Object.entries(record.details ?? {})) details[key] = rows.map(toDetail);
  const values: Record<string, string> = {};
  for (const [key, value] of Object.entries(record.values ?? {})) values[key] = value ?? "";
  return { id: record.id, version: record.version ?? 0, values, details };
}

export function validateRecord(entity: RuntimeEntity, entities: readonly RuntimeEntity[], values: Record<string, string>, details: Record<string, DetailRow[]>, mode: FormMode): Record<string, string> {
  const errors: Record<string, string> = {};
  for (const field of entity.fields) {
    if (!conditionMatches(field.visibleWhen, values)) continue;
    const state = fieldMode(field, mode);
    if (state === "hidden") continue;
    const value = values[field.id] ?? "";
    if (field.required && value.trim() === "" && state === "editable") errors[field.id] = `${field.label} is required.`;
    else if (field.maxLength && value.length > field.maxLength) errors[field.id] = `${field.label} must be ${field.maxLength} characters or fewer.`;
    else if ((field.component === "number" || field.component === "decimal") && value.trim() !== "") {
      if (!/^-?\d+(\.\d+)?$/.test(value.trim())) errors[field.id] = `${field.label} must be a number.`;
      else {
        const parsed = Number(value);
        if (field.minimum != null && parsed < field.minimum) errors[field.id] = `${field.label} is below the minimum.`;
        if (field.maximum != null && parsed > field.maximum) errors[field.id] = `${field.label} is above the maximum.`;
        const scale = field.scale ?? (field.component === "number" ? 0 : null);
        const fraction = value.trim().split(".")[1]?.length ?? 0;
        if (scale != null && fraction > scale) errors[field.id] = `${field.label} allows ${scale} decimal places.`;
      }
    } else if (field.component === "select" && value !== "" && !field.options.some((option) => option.value === value)) {
      errors[field.id] = `${field.label} is not an allowed value.`;
    }
  }

  for (const detail of entity.details) {
    const child = entities.find((item) => item.id === detail.childEntityId);
    if (!child) continue;
    (details[detail.id] ?? []).forEach((row, index) => {
      const rowErrors = validateRecord(child, entities, row.values, row.details, row.id ? "edit" : "create");
      for (const [fieldId, message] of Object.entries(rowErrors)) errors[`${detail.id}.${index}.${fieldId}`] = message;
    });
  }
  return errors;
}

export function applyListQuery(entity: RuntimeEntity, rows: readonly RuntimeRecord[], query: { search?: string; sort?: string; direction?: string; sorts?: { id: string; direction: string }[]; group?: string; page?: number; pageSize?: number; filters?: Record<string, string> }): { items: RuntimeRecord[]; total: number; page: number; pageSize: number } {
  const sorts = query.sorts && query.sorts.length > 0
    ? query.sorts
    : query.sort
      ? [{ id: query.sort, direction: query.direction || "asc" }]
      : entity.list.defaultSort
        ? [{ id: entity.list.defaultSort, direction: query.direction || entity.list.defaultDirection || "asc" }]
        : [];
  for (const sort of sorts) {
    if (!entity.fields.some((field) => field.id === sort.id && field.sortable)) throw new Error(`'${sort.id}' cannot be sorted.`);
  }
  if (query.group && !canGroup(entity, query.group)) throw new Error(`'${query.group}' cannot group this list.`);
  for (const key of Object.keys(query.filters ?? {})) {
    if (!entity.fields.some((field) => field.id === key && field.filterable)) throw new Error(`'${key}' cannot be filtered.`);
  }
  let items = [...rows];
  const search = query.search?.trim();
  if (search) {
    const fields = entity.fields.filter((field) => field.searchable).map((field) => field.id);
    items = items.filter((row) => fields.some((field) => (row.values[field] ?? "").toLowerCase().includes(search.toLowerCase())));
  }
  for (const [key, value] of Object.entries(query.filters ?? {})) {
    if (!value) continue;
    const field = entity.fields.find((item) => item.id === key);
    items = items.filter((row) => matchesFilter(field, row.values[key] ?? "", value));
  }
  const ordered = query.group ? [{ id: query.group, direction: "asc" }, ...sorts.filter((sort) => sort.id !== query.group)] : sorts;
  if (ordered.length > 0) {
    items.sort((left, right) => {
      for (const sort of ordered) {
        const field = entity.fields.find((item) => item.id === sort.id);
        const compared = compareField(field, left.values[sort.id] ?? null, right.values[sort.id] ?? null, sort.direction === "desc");
        if (compared !== 0) return compared;
      }
      return left.id.localeCompare(right.id);
    });
  }
  const pageSize = !query.pageSize || query.pageSize < 1 || query.pageSize > 100 ? entity.list.pageSize : query.pageSize;
  const page = !query.page || query.page < 1 ? 1 : query.page;
  return { items: items.slice((page - 1) * pageSize, page * pageSize), total: items.length, page, pageSize };
}

function canGroup(entity: RuntimeEntity, fieldId: string): boolean {
  const field = entity.fields.find((item) => item.id === fieldId);
  if (!field?.sortable) return false;
  return !entity.list.groupable || entity.list.groupable.length === 0 || entity.list.groupable.includes(fieldId);
}

function matchesFilter(field: RuntimeEntity["fields"][number] | undefined, actual: string, expected: string): boolean {
  if (!field) return false;
  if (field.component === "text" || field.component === "multiline" || field.component === "barcode") return actual.toLowerCase().includes(expected.toLowerCase());
  if (field.component === "number" || field.component === "decimal") return Number(actual) === Number(expected);
  return actual.toLowerCase() === expected.toLowerCase();
}

function compareField(field: RuntimeEntity["fields"][number] | undefined, left: string | null, right: string | null, descending: boolean): number {
  if (field?.component === "number" || field?.component === "decimal") {
    const leftBlank = left == null || left.trim() === "";
    const rightBlank = right == null || right.trim() === "";
    if (leftBlank && rightBlank) return 0;
    if (leftBlank) return 1;
    if (rightBlank) return -1;
    const compared = Number(left) - Number(right);
    if (!Number.isNaN(compared) && compared !== 0) return descending ? -Math.sign(compared) : Math.sign(compared);
  }
  const text = (left ?? "").localeCompare(right ?? "", undefined, { sensitivity: "base" });
  return descending ? -text : text;
}

export function resolveFieldComponent(component: string): string | null {
  const known = ["text", "multiline", "number", "decimal", "boolean", "select", "lookup", "barcode", "date"];
  return known.includes(component) ? component : null;
}
