export interface RuntimeOption {
  value: string;
  label: string;
}

export interface RuntimeField {
  id: string;
  label: string;
  description?: string | null;
  component: string;
  required: boolean;
  readOnly: boolean;
  maxLength?: number | null;
  precision?: number | null;
  scale?: number | null;
  minimum?: number | null;
  maximum?: number | null;
  defaultValue?: string | null;
  lookupEntityId?: string | null;
  options: RuntimeOption[];
  searchable: boolean;
  sortable: boolean;
  filterable: boolean;
  responsive: string;
  visibleWhen?: string | null;
  enabledWhen?: string | null;
  createMode: "editable" | "readonly" | "hidden";
  editMode: "editable" | "readonly" | "hidden";
  viewMode: "editable" | "readonly" | "hidden";
  permission?: string | null;
}

export interface RuntimeSection {
  id: string;
  label: string;
  tab?: string | null;
  fieldIds: string[];
  actionIds: string[];
}

export interface RuntimeDetail {
  id: string;
  label: string;
  childEntityId: string;
  presentation: "inline" | "popup";
  columns: string[];
  allowAdd: boolean;
  allowEdit: boolean;
  allowDelete: boolean;
}

export interface RuntimeAction {
  id: string;
  label: string;
  commandId: string;
  placement: "form" | "section" | "row" | "bulk" | "detail";
  modes: string[];
  permission?: string | null;
  entitlement?: string | null;
  confirm: boolean;
  visibleWhen?: string | null;
  opensEntityId?: string | null;
}

export interface RuntimeList {
  columns: string[];
  defaultSort?: string | null;
  defaultDirection: string;
  search: boolean;
  filter: boolean;
  pageSize: number;
  rowActions: string[];
  bulkActions: string[];
  allowCreate: boolean;
  allowView: boolean;
  allowEdit: boolean;
  /** Omitted or 1 is the current list presentation contract. */
  schemaVersion?: number;
  primaryField?: string | null;
  /** Columns a user may show. Omitted means `columns` are the only available columns. */
  availableColumns?: string[];
  mobileSecondary?: string[];
  mobileStatus?: string[];
  mobileValue?: string | null;
  /** Omitted or empty means every sortable available column can group the list. */
  groupable?: string[];
  allowClone?: boolean;
  allowDelete?: boolean;
  cloneOmit?: string[];
  deletePermission?: string | null;
}

export interface ListSortPreference {
  id: string;
  direction: "asc" | "desc";
}

export interface ListViewPreference {
  schemaVersion?: number;
  visibleColumns: string[];
  columnOrder: string[];
  columnWidths: Record<string, number>;
  sorts: ListSortPreference[];
  grouping: string[];
  pageSize: number;
}

export interface RuntimeEntity {
  id: string;
  pluginId: string;
  name: string;
  description: string;
  notice?: string | null;
  routeKeys: string[];
  completeness: "operational" | "foundation";
  persistence: "service" | "parent";
  recordKind?: string | null;
  saveCommand?: string | null;
  offline: boolean;
  permission?: string | null;
  entitlement?: string | null;
  routeDefaults: Record<string, Record<string, string>>;
  fields: RuntimeField[];
  list: RuntimeList;
  sections: RuntimeSection[];
  details: RuntimeDetail[];
  actions: RuntimeAction[];
}

export interface RuntimeMenu {
  id: string;
  pluginId: string;
  label: string;
  parentId?: string | null;
  order: number;
  icon?: string | null;
  routeKey?: string | null;
  entityId?: string | null;
  open: "list" | "create";
  permission?: string | null;
  entitlement?: string | null;
  accessOutcome?: string | null;
  accessMessage?: string | null;
}

export interface RuntimeDocument {
  applicationCode: string;
  activePlugins: string[];
  permissions: string[];
  entitlements: string[];
  menus: RuntimeMenu[];
  entities: RuntimeEntity[];
}

export interface DetailRow {
  id: string;
  version: number;
  values: Record<string, string>;
  details: Record<string, DetailRow[]>;
}

export interface RuntimeRecord {
  id: string;
  version: number;
  values: Record<string, string | null>;
  details: Record<string, RuntimeRecord[]>;
}

export interface RuntimePage {
  items: RuntimeRecord[];
  total: number;
  page: number;
  pageSize: number;
}

export interface RuntimeLookup {
  id: string;
  label: string;
}

export type FormMode = "create" | "edit" | "view";

export interface SaveBody {
  version: number;
  values: Record<string, string>;
  details: Record<string, DetailRow[]>;
}
