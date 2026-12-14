import { useCallback, useEffect, useId, useMemo, useRef, useState } from "react";
import { ApiClientError, isRequestCancelled } from "@eaos/api-client";
import { Plus, Search, Settings2 } from "lucide-react";
import { Button, DataTable } from "@eaos/ui";
import { StatusBanner } from "../components/StatusBanner";
import {
  createStudioAppConfigurationApi,
  displayConfigurationValue,
  publicConfigurationError,
  scopeTypes,
  valueTypes,
  type AppConfigurationApi,
  type AppConfigurationPage,
  type AppConfigurationRecord,
  type ConfigurationStatus,
  type ScopeType,
  type ValueType
} from "../services/appConfigurationApi";
import {
  emptyConfigurationForm,
  formValueFromRecord,
  toConfigurationWrite,
  validateConfigurationForm,
  type ConfigurationForm,
  type FieldValidationError
} from "./validation";

const pageSize = 25;

interface ScreenNotice {
  tone: "success" | "error" | "warning";
  message: string;
  correlationId?: string;
}

interface EditingState {
  id: string;
  etag: string;
  server?: AppConfigurationRecord;
}

export function AppConfigurationScreen({ api }: { api?: AppConfigurationApi }) {
  const resolved = useMemo(() => resolveApi(api), [api]);
  if (!resolved.api)
    return <StatusPanel title="SaaS Management API is not configured" message={resolved.configurationError ?? "The SaaS Management API address is not configured."} />;
  return <ConfigurationWorkspace api={resolved.api} />;
}

function ConfigurationWorkspace({ api }: { api: AppConfigurationApi }) {
  const [search, setSearch] = useState("");
  const [appliedSearch, setAppliedSearch] = useState("");
  const [scope, setScope] = useState<ScopeType | "">("");
  const [status, setStatus] = useState<ConfigurationStatus | "All">("All");
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<AppConfigurationPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [listError, setListError] = useState<ScreenNotice | null>(null);
  const [stale, setStale] = useState(false);
  const [notice, setNotice] = useState<ScreenNotice | null>(null);
  const [selected, setSelected] = useState<AppConfigurationRecord | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<EditingState | null>(null);
  const [form, setForm] = useState<ConfigurationForm>(emptyConfigurationForm);
  const [fieldErrors, setFieldErrors] = useState<FieldValidationError[]>([]);
  const [conflict, setConflict] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [deprecateTarget, setDeprecateTarget] = useState<AppConfigurationRecord | null>(null);
  const [deprecating, setDeprecating] = useState(false);
  const [deprecateConflict, setDeprecateConflict] = useState(false);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setAppliedSearch(search.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [search]);

  const load = useCallback(async (signal: AbortSignal, mode: "initial" | "refresh") => {
    if (mode === "initial")
      setLoading(true);
    else
      setRefreshing(true);
    try {
      const response = await api.getConfigurations({
        search: appliedSearch,
        scopeType: scope,
        status,
        page,
        pageSize,
        signal
      });
      if (signal.aborted)
        return;
      setResult(response.body);
      setListError(null);
      setStale(false);
    } catch (error) {
      if (isAborted(error) || signal.aborted)
        return;
      const described = describeError(error);
      setListError(described);
      setStale(result !== null);
    } finally {
      if (!signal.aborted) {
        setLoading(false);
        setRefreshing(false);
      }
    }
  }, [api, appliedSearch, page, result, scope, status]);

  useEffect(() => {
    const controller = new AbortController();
    void load(controller.signal, result ? "refresh" : "initial");
    return () => controller.abort();
  }, [appliedSearch, scope, status, page, api]);

  async function reload() {
    const controller = new AbortController();
    await load(controller.signal, "refresh");
  }

  async function openDetails(record: AppConfigurationRecord) {
    setSelected(record);
    setDetailLoading(true);
    try {
      const response = await api.getConfiguration(record.id);
      setSelected(response.body);
    } catch (error) {
      if (!isAborted(error))
        setNotice(describeError(error));
    } finally {
      setDetailLoading(false);
    }
  }

  function openCreate() {
    setEditing(null);
    setForm(emptyConfigurationForm());
    setFieldErrors([]);
    setConflict(false);
    setFormOpen(true);
  }

  function openEdit(record: AppConfigurationRecord) {
    if (record.status !== "Active")
      return;
    if (record.valueType === "SecretReference" || record.secretReferenceConfigured) {
      setNotice({ tone: "warning", message: "Secret management is not available in this increment. This secret reference can be viewed and deprecated, but not edited." });
      void openDetails(record);
      return;
    }
    setEditing({ id: record.id, etag: record.eTag, server: record });
    setForm({
      label: record.label,
      key: record.key,
      scopeType: record.scopeType,
      scopeId: record.scopeId ?? "",
      valueType: record.valueType,
      value: formValueFromRecord(record.value, record.valueType),
      schemaVersion: String(record.schemaVersion),
      description: record.description ?? "",
      category: record.category ?? ""
    });
    setFieldErrors([]);
    setConflict(false);
    setFormOpen(true);
  }

  async function submitForm() {
    const errors = validateConfigurationForm(form);
    setFieldErrors(errors);
    if (errors.length > 0 || conflict)
      return;
    setSubmitting(true);
    try {
      const write = toConfigurationWrite(form);
      const response = editing
        ? await api.updateConfiguration(editing.id, write, editing.etag)
        : await api.createConfiguration(write);
      setFormOpen(false);
      setNotice({ tone: "success", message: editing ? "Configuration updated." : "Configuration created." });
      await reload();
      setSelected(response.body);
    } catch (error) {
      const described = describeError(error);
      if (described.status === 412 && editing) {
        setConflict(true);
        setNotice(described);
        return;
      }
      if (described.status === 409)
        setNotice(described);
      else
        setNotice(described);
      setFieldErrors(described.fieldErrors);
    } finally {
      setSubmitting(false);
    }
  }

  async function reloadLatest() {
    if (!editing)
      return;
    setSubmitting(true);
    try {
      const response = await api.getConfiguration(editing.id);
      setEditing({ id: response.body.id, etag: response.body.eTag, server: response.body });
      setConflict(false);
      setNotice({ tone: "success", message: "Latest configuration loaded. Review your draft, then save again." });
    } catch (error) {
      setNotice(describeError(error));
    } finally {
      setSubmitting(false);
    }
  }

  async function confirmDeprecate() {
    if (!deprecateTarget)
      return;
    if (deprecateConflict) {
      setDeprecateTarget(null);
      setDeprecateConflict(false);
      await reload();
      return;
    }
    setDeprecating(true);
    try {
      const response = await api.deprecateConfiguration(deprecateTarget.id, deprecateTarget.eTag);
      setSelected(response.body);
      setDeprecateTarget(null);
      setNotice({ tone: "success", message: "Configuration deprecated. The record remains available for inspection." });
      await reload();
    } catch (error) {
      const described = describeError(error);
      if (described.status === 412)
        setDeprecateConflict(true);
      setNotice(described);
    } finally {
      setDeprecating(false);
    }
  }

  const items = result?.items ?? [];
  const totalCount = result?.totalCount ?? 0;
  const pageCount = Math.max(1, Math.ceil(totalCount / pageSize));
  const filtersActive = appliedSearch !== "" || scope !== "" || status !== "All";
  const unavailable = (result?.ownerScopes ?? []).filter(item => !item.enabled);

  return <>
    <div className="page-heading">
      <div>
        <div className="eyebrow">PLATFORM SETTINGS</div>
        <h1>App Configuration</h1>
        <p>Manage typed platform configuration stored by SaaS Management.</p>
      </div>
      <button className="primary" onClick={openCreate}><Plus size={16} /> Add configuration</button>
    </div>

    <div className="info-banner">
      <div>
        <strong>Platform-owned configuration</strong>
        <p>Records are loaded from the SaaS Management API. Product and tenant configuration stay unavailable until trusted tenant context and tenant database routing exist.</p>
      </div>
    </div>
    {unavailable.length > 0 && <div className="unavailable-list">{unavailable.map(item => <p key={item.ownerType}><strong>{item.ownerType} configuration is not enabled.</strong> {item.unavailableReason}</p>)}</div>}
    {notice && <Notice notice={notice} onClose={() => setNotice(null)} />}
    {listError && <Notice notice={listError} actionLabel="Retry" onAction={() => void reload()} onClose={() => setListError(null)} />}
    {stale && <p className="stale-note" role="status">The list below may be stale because the latest request failed.</p>}

    <div className="toolbar">
      <div className="search-field"><Search size={16} /><input aria-label="Search configuration" value={search} onChange={event => setSearch(event.target.value)} placeholder="Search configuration..." /></div>
      <select aria-label="Scope filter" value={scope} onChange={event => { setScope(event.target.value as ScopeType | ""); setPage(1); }}>
        <option value="">All scopes</option>
        {scopeTypes.map(item => <option key={item} value={item}>{item}</option>)}
      </select>
      <select aria-label="Status filter" value={status} onChange={event => { setStatus(event.target.value as ConfigurationStatus | "All"); setPage(1); }}>
        <option value="All">All statuses</option>
        <option value="Active">Active</option>
        <option value="Deprecated">Deprecated</option>
      </select>
      <button className="secondary" type="button" onClick={() => { setSearch(""); setAppliedSearch(""); setScope(""); setStatus("All"); setPage(1); }} disabled={!filtersActive && search === ""}>Clear filters</button>
      <span className="result-count">{loading ? "Loading settings" : `${items.length} of ${totalCount} settings`}</span>
    </div>

    <div className="table-panel" aria-busy={loading || refreshing}>
      {loading && <div className="empty" role="status">Loading configuration…</div>}
      {!loading && !listError && items.length === 0 && <div className="empty">{filtersActive ? "No configuration entries match your search." : "No platform configuration has been created yet."}{!filtersActive && <div><button className="primary" onClick={openCreate}>Add configuration</button></div>}</div>}
      {!loading && items.length > 0 && <DataTable
        label="Platform configuration"
        data={items}
        getRowId={(item) => item.id}
        enableGlobalFilter={false}
        showPagination={false}
        columns={[
          { id: "configuration", header: "Configuration", accessor: (item) => item.label, cell: ({ row }) => <button className="config-link" type="button" onClick={() => void openDetails(row)}><span className="config-name">{row.label}</span><code>{row.key}</code>{row.description && <small>{row.description}</small>}</button> },
          { id: "scope", header: "Scope", accessor: (item) => item.scopeType, cell: ({ row }) => <span className="scope-pill">{row.scopeType}{row.scopeId ? ` · ${row.scopeId}` : ""}</span> },
          { id: "type", header: "Type", accessor: (item) => item.valueType, cell: ({ row }) => <span className="type-label">{row.valueType}</span> },
          { id: "status", header: "Status", accessor: (item) => item.status },
          { id: "value", header: "Value", cell: ({ row }) => <div className="value-cell">{row.valueType === "Boolean" && !row.secretReferenceConfigured ? <span className={`toggle ${row.value === true ? "on" : ""}`}><i /></span> : displayConfigurationValue(row)}</div> },
          { id: "actions", header: "Actions", cell: ({ row }) => <div className="row-actions">
            <Button type="button" variant="outline" size="sm" onClick={() => openEdit(row)} disabled={row.status !== "Active" || row.secretReferenceConfigured} title={row.secretReferenceConfigured ? "Secret references cannot be edited in this increment" : row.status !== "Active" ? "Deprecated configuration cannot be edited" : "Edit"} aria-label={`Edit ${row.label}`}><Settings2 size={15} /></Button>
            <Button type="button" action="delete" size="sm" onClick={() => { setDeprecateConflict(false); setDeprecateTarget(row); }} disabled={row.status !== "Active"} title={row.status === "Deprecated" ? "This configuration is already deprecated" : "Deprecate"} aria-label={`Deprecate ${row.label}`}>Deprecate</Button>
          </div> }
        ]}
      />}
    </div>
    <div className="pager">
      <button className="secondary" type="button" onClick={() => setPage(current => Math.max(1, current - 1))} disabled={page <= 1 || loading}>Previous</button>
      <span>Page {page} of {pageCount}</span>
      <button className="secondary" type="button" onClick={() => setPage(current => current + 1)} disabled={page >= pageCount || loading}>Next</button>
    </div>

    {selected && <Detail record={selected} loading={detailLoading} onEdit={() => openEdit(selected)} onDeprecate={() => { setDeprecateConflict(false); setDeprecateTarget(selected); }} />}
    {formOpen && <ConfigurationDialog
      editing={editing}
      form={form}
      setForm={setForm}
      fieldErrors={fieldErrors}
      conflict={conflict}
      submitting={submitting}
      onClose={() => { if (!submitting) setFormOpen(false); }}
      onSubmit={() => void submitForm()}
      onReload={() => void reloadLatest()}
    />}
    {deprecateTarget && <DeprecateDialog
      record={deprecateTarget}
      pending={deprecating}
      conflict={deprecateConflict}
      onClose={() => { if (!deprecating) { setDeprecateTarget(null); setDeprecateConflict(false); } }}
      onConfirm={() => void confirmDeprecate()}
    />}
  </>;
}

function Detail({ record, loading, onEdit, onDeprecate }: { record: AppConfigurationRecord; loading: boolean; onEdit: () => void; onDeprecate: () => void }) {
  return <section className="panel detail-panel" aria-busy={loading}>
    <div className="panel-head"><div><h3>{record.label}</h3><p>{record.key}</p></div>{loading && <span role="status">Loading details…</span>}</div>
    <dl className="detail-grid">
      <div><dt>Scope</dt><dd>{record.scopeType}{record.scopeId ? ` · ${record.scopeId}` : ""}</dd></div>
      <div><dt>Value type</dt><dd>{record.valueType}</dd></div>
      <div><dt>Status</dt><dd>{record.status}</dd></div>
      <div><dt>Value</dt><dd>{displayConfigurationValue(record)}</dd></div>
      <div><dt>Schema version</dt><dd>{record.schemaVersion}</dd></div>
      <div><dt>Category</dt><dd>{record.category || "—"}</dd></div>
      <div><dt>Updated</dt><dd>{record.updatedAtUtc}</dd></div>
      <div><dt>Description</dt><dd>{record.description || "—"}</dd></div>
    </dl>
    <div className="modal-actions">
      <button className="secondary" type="button" onClick={onEdit} disabled={record.status !== "Active" || record.secretReferenceConfigured}>Edit</button>
      <button className="secondary" type="button" onClick={onDeprecate} disabled={record.status !== "Active"}>Deprecate</button>
    </div>
  </section>;
}

function ConfigurationDialog({ editing, form, setForm, fieldErrors, conflict, submitting, onClose, onSubmit, onReload }: {
  editing: EditingState | null;
  form: ConfigurationForm;
  setForm: React.Dispatch<React.SetStateAction<ConfigurationForm>>;
  fieldErrors: FieldValidationError[];
  conflict: boolean;
  submitting: boolean;
  onClose: () => void;
  onSubmit: () => void;
  onReload: () => void;
}) {
  const titleId = useId();
  const dialogRef = useDialogBehavior(onClose);
  const secretBlocked = form.valueType === "SecretReference";
  function update<K extends keyof ConfigurationForm>(key: K, value: ConfigurationForm[K]) {
    setForm(current => ({ ...current, [key]: value }));
  }
  return <div className="modal-backdrop"><div className="modal" role="dialog" aria-modal="true" aria-labelledby={titleId} ref={dialogRef}>
    <div className="modal-head"><div><h2 id={titleId}>{editing ? "Edit configuration" : "Add configuration"}</h2><p>Platform owner context is resolved by the SaaS Management host.</p></div><button className="icon-btn" type="button" onClick={onClose} aria-label="Close configuration dialog">Close</button></div>
    {conflict && <div className="conflict-box" role="alert">
      <strong>This configuration changed elsewhere.</strong>
      <p>Your draft is preserved. Reload the latest version before saving again. The newer value will not be overwritten automatically.</p>
      {editing?.server && <p>Latest server value: {displayConfigurationValue(editing.server)}</p>}
      <button className="secondary" type="button" onClick={onReload} disabled={submitting}>Reload latest</button>
    </div>}
    <div className="form-grid">
      <Field label="Display label" name="label" error={errorFor(fieldErrors, "label")}><input id="config-label" value={form.label} onChange={event => update("label", event.target.value)} /></Field>
      <Field label="Configuration key" name="key" error={errorFor(fieldErrors, "key")}><input id="config-key" value={form.key} disabled={editing !== null} onChange={event => update("key", event.target.value)} /></Field>
      <Field label="Scope type" name="scopeType" error={errorFor(fieldErrors, "scopeType")}><select id="config-scopeType" value={form.scopeType} disabled={editing !== null} onChange={event => update("scopeType", event.target.value as ScopeType)}>{scopeTypes.map(item => <option key={item}>{item}</option>)}</select></Field>
      <Field label="Scope identifier" name="scopeId" error={errorFor(fieldErrors, "scopeId")}><input id="config-scopeId" value={form.scopeId} disabled={editing !== null || form.scopeType === "Application"} onChange={event => update("scopeId", event.target.value)} placeholder={form.scopeType === "Application" ? "Not used for application scope" : "lowercase-id"} /></Field>
      <Field label="Value type" name="valueType" error={errorFor(fieldErrors, "valueType")}><select id="config-valueType" value={form.valueType} onChange={event => update("valueType", event.target.value as ValueType)}>{valueTypes.map(item => <option key={item}>{item}</option>)}</select></Field>
      <Field label="Schema version" name="schemaVersion" error={errorFor(fieldErrors, "schemaVersion")}><input id="config-schemaVersion" inputMode="numeric" value={form.schemaVersion} onChange={event => update("schemaVersion", event.target.value)} /></Field>
      <Field label="Value" name="value" error={errorFor(fieldErrors, "value")} wide>
        {secretBlocked
          ? <p id="config-value-note">Secret management is not available in this increment. Do not enter secret material or a secret reference token.</p>
          : form.valueType === "Boolean"
            ? <select id="config-value" value={form.value} onChange={event => update("value", event.target.value)}><option value="">Select a value</option><option value="true">true</option><option value="false">false</option></select>
            : <textarea id="config-value" value={form.value} onChange={event => update("value", event.target.value)} rows={form.valueType === "Json" ? 6 : 3} />}
      </Field>
      <Field label="Description" name="description" error={errorFor(fieldErrors, "description")} wide><textarea id="config-description" value={form.description} onChange={event => update("description", event.target.value)} rows={2} /></Field>
      <Field label="Category" name="category" error={errorFor(fieldErrors, "category")}><input id="config-category" value={form.category} onChange={event => update("category", event.target.value)} /></Field>
    </div>
    <div className="modal-actions">
      <Button variant="danger" type="button" onClick={onClose} disabled={submitting}>Cancel</Button>
      <Button variant="success" type="button" onClick={onSubmit} disabled={submitting || conflict || secretBlocked}>{submitting ? "Saving…" : "Save configuration"}</Button>
    </div>
  </div></div>;
}

function DeprecateDialog({ record, pending, conflict, onClose, onConfirm }: { record: AppConfigurationRecord; pending: boolean; conflict: boolean; onClose: () => void; onConfirm: () => void }) {
  const titleId = useId();
  const dialogRef = useDialogBehavior(onClose);
  return <div className="modal-backdrop"><div className="modal" role="dialog" aria-modal="true" aria-labelledby={titleId} ref={dialogRef}>
    <div className="modal-head"><div><h2 id={titleId}>Deprecate {record.label}</h2><p>Key {record.key}. The record stays available for inspection and is not deleted.</p></div></div>
    {conflict && <p role="alert">This configuration changed elsewhere. Refresh the list before trying again.</p>}
    <div className="modal-actions">
      <Button variant="danger" type="button" onClick={onClose} disabled={pending}>Cancel</Button>
      <button className="primary" type="button" onClick={onConfirm} disabled={pending}>{pending ? "Working…" : conflict ? "Refresh" : "Deprecate configuration"}</button>
    </div>
  </div></div>;
}

function Field({ label, name, error, wide, children }: { label: string; name: string; error?: string; wide?: boolean; children: React.ReactNode }) {
  return <label className={wide ? "full" : undefined} htmlFor={`config-${name}`}>{label}{children}{error && <span className="field-error" id={`${name}-error`} role="alert">{error}</span>}</label>;
}

function Notice({ notice, onClose, onAction, actionLabel }: { notice: ScreenNotice; onClose?: () => void; onAction?: () => void; actionLabel?: string }) {
  const message = `${notice.message}${notice.correlationId ? ` Correlation ${notice.correlationId}.` : ""}`;
  return <StatusBanner
    tone={notice.tone}
    message={message}
    onDismiss={onClose}
    action={onAction ? <button className="secondary" type="button" onClick={onAction}>{actionLabel}</button> : undefined}
  />;
}

function StatusPanel({ title, message }: { title: string; message: string }) {
  return <section className="panel"><h2>{title}</h2><p>{message}</p></section>;
}

function useDialogBehavior(onClose: () => void) {
  const ref = useRef<HTMLDivElement>(null);
  const onCloseRef = useRef(onClose);
  onCloseRef.current = onClose;
  useEffect(() => {
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    ref.current?.querySelector<HTMLElement>("input, select, textarea")?.focus();
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape")
        onCloseRef.current();
    }
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("keydown", onKey);
      previous?.focus();
    };
  }, []);
  return ref;
}

function resolveApi(api: AppConfigurationApi | undefined): { api?: AppConfigurationApi; configurationError?: string } {
  if (api)
    return { api };
  const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL;
  if (!baseUrl?.trim())
    return { configurationError: "Set VITE_SAAS_MANAGEMENT_API_URL to the SaaS Management host. Do not supply a platform owner or tenant id from the browser." };
  return { api: createStudioAppConfigurationApi(baseUrl) };
}

function errorFor(errors: FieldValidationError[], field: string): string | undefined {
  return errors.find(error => error.field === field)?.message;
}

function isAborted(error: unknown): boolean {
  return isRequestCancelled(error);
}

function describeError(error: unknown): ScreenNotice & { status: number; fieldErrors: FieldValidationError[] } {
  if (!(error instanceof ApiClientError))
    return { tone: "error", status: 0, message: "The request could not be completed.", fieldErrors: [] };
  if (error.status === 428)
    console.error("App configuration precondition missing", { status: error.status, code: error.code, correlationId: error.correlationId });
  const fieldErrors = error.errors.map(item => ({ field: item.field, message: item.message }));
  const correlationId = error.correlationId;
  if (error.network)
    return { tone: "error", status: 0, message: "The SaaS Management API could not be reached.", correlationId, fieldErrors };
  if (error.status === 401)
    return { tone: "error", status: 401, message: "The SaaS Management development identity is unavailable or disabled. This browser cannot create a platform identity.", correlationId, fieldErrors };
  if (error.status === 403)
    return { tone: "error", status: 403, message: "You do not have access to platform configuration.", correlationId, fieldErrors };
  if (error.status === 404)
    return { tone: "error", status: 404, message: "The configuration is not available in the trusted platform owner boundary.", correlationId, fieldErrors };
  if (error.status === 409)
    return { tone: "error", status: 409, message: publicConfigurationError(error.detail) ?? "A configuration already exists for this scope and key.", correlationId, fieldErrors };
  if (error.status === 412)
    return { tone: "warning", status: 412, message: "This configuration changed elsewhere. Reload the latest version before saving again.", correlationId, fieldErrors };
  if (error.status === 428)
    return { tone: "error", status: 428, message: "The change could not be saved because its concurrency token was missing.", correlationId, fieldErrors };
  if (error.status === 501)
    return { tone: "warning", status: 501, message: publicConfigurationError(error.detail) ?? "This configuration capability is not enabled.", correlationId, fieldErrors };
  if (error.status >= 500)
    return { tone: "error", status: error.status, message: "The request could not be completed.", correlationId, fieldErrors };
  return { tone: "error", status: error.status, message: publicConfigurationError(error.detail) ?? error.title, correlationId, fieldErrors };
}
