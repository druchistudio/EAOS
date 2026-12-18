import { useEffect, useMemo, useRef, useState } from "react";
import { Button, FormSection, Lookup, Select } from "@eaos/ui";
import { applyListQuery, blankValues, conditionMatches, detailsFrom, fieldMode, resolveFieldComponent, validateRecord, valuesFrom } from "./engine";
import { ListViewEngine } from "./MenuList";
import type { DetailRow, FormMode, RuntimeEntity, RuntimeField, RuntimeLookup, RuntimeRecord, SaveBody } from "./types";

export interface FormServices {
  lookups: Record<string, RuntimeLookup[]>;
  ensureLookup: (entityId: string, fieldId: string) => void;
  query: (routeKey: string) => Promise<RuntimeRecord[]>;
  save: (entity: RuntimeEntity, body: SaveBody, recordId?: string) => Promise<RuntimeRecord>;
  command: (entity: RuntimeEntity, commandId: string, body: SaveBody) => Promise<RuntimeRecord>;
}

type Popup =
  | { key: string; kind: "detail"; title: string; entity: RuntimeEntity; row: DetailRow; record: RuntimeRecord; onCommit: (row: DetailRow) => void }
  | { key: string; kind: "pick"; title: string; entity: RuntimeEntity; rows: RuntimeRecord[]; search: string; onPick: (id: string) => void }
  | { key: string; kind: "create"; title: string; entity: RuntimeEntity; onCommit: (record: RuntimeRecord) => void };

let popupSequence = 0;

/**
 * Semantic seed for create/edit hydration. Parent renders often pass a new
 * `defaults` or `record` object with the same content (for example after
 * markDirty). Object identity must not wipe in-progress edits.
 */
function formSeedKey(
  entity: RuntimeEntity,
  mode: FormMode,
  record: RuntimeRecord | null,
  defaults: Record<string, string> | undefined
): string {
  return JSON.stringify({
    entityId: entity.id,
    mode,
    fields: entity.fields.map((field) => [field.id, field.defaultValue ?? null]),
    detailIds: entity.details.map((detail) => detail.id),
    recordId: record?.id ?? "",
    recordVersion: record?.version ?? 0,
    recordValues: record?.values ?? null,
    recordDetails: record?.details ?? null,
    defaults: defaults ?? null
  });
}

export function FormViewEngine({
  entity,
  entities,
  mode,
  record,
  defaults,
  services,
  host = "workspace",
  serverError,
  onDirty,
  onBind,
  onCommit,
  onCancel
}: {
  entity: RuntimeEntity;
  entities: readonly RuntimeEntity[];
  mode: FormMode;
  record: RuntimeRecord | null;
  defaults?: Record<string, string>;
  services: FormServices;
  host?: "workspace" | "popup";
  serverError?: string | null;
  onDirty?: (dirty: boolean) => void;
  onBind?: (submit: () => Promise<{ recordId: string }>) => void;
  onCommit?: (row: DetailRow) => void;
  onCancel?: () => void;
}) {
  const seedKey = useMemo(() => formSeedKey(entity, mode, record, defaults), [entity, mode, record, defaults]);
  const initialValues = useMemo(() => valuesFrom(record, entity, defaults), [seedKey, record, entity, defaults]);
  const initialDetails = useMemo(() => detailsFrom(record, entity), [seedKey, record, entity]);
  const [values, setValues] = useState(initialValues);
  const [details, setDetails] = useState(initialDetails);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState<string | null>(serverError ?? null);
  const [tab, setTab] = useState(entity.sections.find((section) => section.tab)?.tab ?? "");
  const [pending, setPending] = useState<string | null>(null);
  const [stack, setStack] = useState<Popup[]>([]);
  const [collapsedSections, setCollapsedSections] = useState<Record<string, boolean>>({});
  const dirty = JSON.stringify({ values, details }) !== JSON.stringify({ values: initialValues, details: initialDetails });
  const onDirtyRef = useRef(onDirty);
  const onBindRef = useRef(onBind);
  const appliedSeedRef = useRef<string | null>(null);
  const dirtyRef = useRef(dirty);
  onDirtyRef.current = onDirty;
  onBindRef.current = onBind;
  dirtyRef.current = dirty;

  useEffect(() => {
    if (appliedSeedRef.current === seedKey) return;
    if (dirtyRef.current && appliedSeedRef.current !== null) return;
    appliedSeedRef.current = seedKey;
    setValues(initialValues);
    setDetails(initialDetails);
    setErrors({});
  }, [seedKey, initialValues, initialDetails]);
  useEffect(() => {
    setCollapsedSections((current) => {
      let changed = false;
      const next = { ...current };
      for (const section of entity.sections) {
        if (section.fieldIds.some((id) => errors[id]) && next[section.id]) {
          next[section.id] = false;
          changed = true;
        }
      }
      return changed ? next : current;
    });
  }, [errors, entity.sections]);
  useEffect(() => { onDirtyRef.current?.(dirty); }, [dirty]);
  useEffect(() => {
    if (host !== "workspace" || mode === "view") return;
    onBindRef.current?.(() => submit(false));
  });

  const tabs = [...new Set(entity.sections.map((section) => section.tab).filter((item): item is string => !!item))];

  async function submit(commitToParent: boolean): Promise<{ recordId: string }> {
    const nextErrors = validateRecord(entity, entities, values, details, mode);
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      setFormError("Correct the highlighted fields.");
      throw new Error("Correct the highlighted fields.");
    }
    const row: DetailRow = { id: record?.id ?? "", version: Number(values.version || record?.version || 0), values, details };
    if (commitToParent || entity.persistence === "parent") {
      onCommit?.(row);
      return { recordId: row.id };
    }
    const body: SaveBody = { version: row.version, values, details };
    try {
      const saved = entity.saveCommand
        ? await services.command(entity, entity.saveCommand, body)
        : await services.save(entity, body, record?.id || undefined);
      setFormError(null);
      return { recordId: saved.id };
    } catch (reason) {
      const fields = reason instanceof Error && "fields" in reason ? (reason as { fields?: { fieldId: string; message: string }[] }).fields ?? [] : [];
      if (fields.length > 0) {
        const mapped: Record<string, string> = {};
        for (const field of fields) mapped[field.fieldId] = field.message;
        setErrors(mapped);
      }
      const message = reason instanceof Error ? reason.message : "Save failed.";
      setFormError(message);
      throw reason instanceof Error ? reason : new Error(message);
    }
  }

  function runAction(actionId: string) {
    const action = entity.actions.find((item) => item.id === actionId);
    if (!action || !conditionMatches(action.visibleWhen, values)) return;
    if (action.confirm && pending !== action.id) {
      setPending(action.id);
      return;
    }
    setPending(null);
    if (action.commandId === "entity.save") {
      void submit(false).catch(() => undefined);
      return;
    }
    const body: SaveBody = { version: Number(values.version || 0), values: { ...values, id: record?.id ?? values.id ?? "" }, details };
    void services.command(entity, action.commandId, body).then(() => setFormError(null)).catch((reason) => setFormError(reason instanceof Error ? reason.message : "The action failed."));
  }

  function openDetail(detailId: string, row?: DetailRow) {
    const detail = entity.details.find((item) => item.id === detailId);
    const child = entities.find((item) => item.id === detail?.childEntityId);
    if (!detail || !child) return;
    const blank = blankRow(child);
    const detailRow = row ?? blank;
    setStack((current) => [...current, {
      key: `popup-${++popupSequence}`,
      kind: "detail",
      title: detail.label,
      entity: child,
      row: detailRow,
      record: detailRecord(detailRow),
      onCommit: (next) => {
        setDetails((currentDetails) => ({
          ...currentDetails,
          [detailId]: row
            ? (currentDetails[detailId] ?? []).map((item) => item === row || (row.id && item.id === row.id) ? next : item)
            : [...(currentDetails[detailId] ?? []), next]
        }));
        setStack((currentStack) => currentStack.slice(0, -1));
      }
    }]);
  }

  return (
    <>
    <form className="runtime-form" data-engine="form" data-entity={entity.id} data-mode={mode} data-dirty={dirty ? "true" : "false"} onSubmit={(event) => { event.preventDefault(); void submit(host === "popup").catch(() => undefined); }}>
      <h2>{entity.name}</h2>
      {entity.notice ? <p className="notice">{entity.notice}</p> : null}
      {formError ? <p className="notice error" role="alert">{formError}</p> : null}
      {tabs.length > 0 ? (
        <div className="actions" role="tablist" aria-label="Form sections">
          {tabs.map((item) => <Button key={item} type="button" variant={item === tab ? "default" : "outline"} onClick={() => setTab(item)}>{item}</Button>)}
        </div>
      ) : null}
      {entity.sections.filter((section) => !section.tab || section.tab === tab).map((section) => (
        <FormSection
          key={section.id}
          id={section.id}
          title={section.label}
          collapsible
          expanded={!collapsedSections[section.id]}
          invalid={section.fieldIds.some((fieldId) => Boolean(errors[fieldId]))}
          onExpandedChange={(expanded) => setCollapsedSections((current) => ({ ...current, [section.id]: !expanded }))}
        >
          <div className="form-grid">
          {section.fieldIds.map((fieldId) => {
            const field = entity.fields.find((item) => item.id === fieldId);
            if (!field || !conditionMatches(field.visibleWhen, values)) return null;
            const state = fieldMode(field, mode);
            if (state === "hidden") return null;
            const enabled = state === "editable" && conditionMatches(field.enabledWhen, values) && !field.readOnly;
            return (
              <FieldControl
                key={field.id}
                field={field}
                value={values[field.id] ?? ""}
                error={errors[field.id]}
                enabled={enabled}
                options={field.lookupEntityId ? services.lookups[field.lookupEntityId] ?? [] : []}
                onChange={(value) => setValues((current) => ({ ...current, [field.id]: value }))}
                onChoose={field.lookupEntityId ? () => chooseLookup(field) : undefined}
              />
            );
          })}
          {entity.actions.filter((action) => action.placement === "section" && section.actionIds.includes(action.id) && action.modes.includes(mode)).map((action) => (
            <Button key={action.id} type="button" variant="outline" onClick={() => runAction(action.id)}>{pending === action.id ? `Confirm ${action.label}` : action.label}</Button>
          ))}
          </div>
        </FormSection>
      ))}
      {entity.details.map((detail) => {
        const child = entities.find((item) => item.id === detail.childEntityId);
        if (!child) return null;
        const rows = details[detail.id] ?? [];
        return (
          <section key={detail.id}>
            <h3>{detail.label}</h3>
            {rows.length === 0 ? <p>No {detail.label.toLowerCase()} yet.</p> : (
              <table className="sheet">
                <thead><tr>{detail.columns.map((column) => <th key={column}>{child.fields.find((field) => field.id === column)?.label ?? column}</th>)}<th>Actions</th></tr></thead>
                <tbody>
                  {rows.map((row, index) => (
                    <tr key={row.id || index}>
                      {detail.columns.map((column) => <td key={column}>{row.values[column] ?? ""}{errors[`${detail.id}.${index}.${column}`] ? <span role="alert"> {errors[`${detail.id}.${index}.${column}`]}</span> : null}</td>)}
                      <td className="actions">
                        {detail.presentation === "inline" ? child.fields.filter((field) => fieldMode(field, mode) !== "hidden").map((field) => (
                          <label key={field.id} className="field">{field.label}
                            <input aria-label={`${detail.label} ${field.label}`} value={row.values[field.id] ?? ""} disabled={mode === "view" || !detail.allowEdit} onChange={(event) => updateInline(detail.id, index, field.id, event.target.value)} />
                          </label>
                        )) : null}
                        {detail.presentation === "popup" && detail.allowEdit && mode !== "view" ? <Button type="button" variant="outline" onClick={() => openDetail(detail.id, row)}>Edit</Button> : null}
                        {detail.allowDelete && mode !== "view" ? <Button type="button" variant="danger" onClick={() => setDetails((current) => ({ ...current, [detail.id]: rows.filter((_, rowIndex) => rowIndex !== index) }))}>Delete</Button> : null}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
            {detail.allowAdd && mode !== "view" ? <Button type="button" variant="outline" onClick={() => detail.presentation === "popup" ? openDetail(detail.id) : setDetails((current) => ({ ...current, [detail.id]: [...rows, blankRow(child)] }))}>Add {detail.label}</Button> : null}
          </section>
        );
      })}
      <div className="actions">
        {entity.actions.filter((action) => action.placement === "form" && action.modes.includes(mode) && conditionMatches(action.visibleWhen, values)).map((action) => (
          <Button key={action.id} type="button" variant="outline" onClick={() => runAction(action.id)}>{pending === action.id ? `Confirm ${action.label}` : action.label}</Button>
        ))}
        {host === "popup" ? (
          <>
            <Button type="submit">{entity.persistence === "parent" ? "Use these values" : "Save"}</Button>
            <Button type="button" variant="danger" onClick={onCancel}>Cancel</Button>
          </>
        ) : null}
      </div>
    </form>
      {stack.length > 0 ? <div className="runtime-backdrop" /> : null}
      {stack.map((popup, index) => (
        <div key={popup.key} className="runtime-popup" role="dialog" aria-label={popup.title} hidden={index !== stack.length - 1}>
          {popup.kind === "detail" ? (
            <FormViewEngine
              entity={popup.entity}
              entities={entities}
              mode={popup.row.id ? "edit" : "create"}
              record={popup.record}
              services={services}
              host="popup"
              onCommit={popup.onCommit}
              onCancel={() => setStack((current) => current.slice(0, -1))}
            />
          ) : null}
          {popup.kind === "pick" ? (
            <PickListView
              entity={popup.entity}
              rows={popup.rows}
              search={popup.search}
              onSearch={(value) => setStack((current) => current.map((item) => item.key === popup.key && item.kind === "pick" ? { ...item, search: value } : item))}
              onPick={(id) => { popup.onPick(id); setStack((current) => current.slice(0, -1)); }}
            />
          ) : null}
          {popup.kind === "create" ? (
            <FormViewEngine
              entity={popup.entity}
              entities={entities}
              mode="create"
              record={null}
              services={services}
              host="popup"
              onCommit={(row) => {
                void services.save(popup.entity, { version: 0, values: row.values, details: row.details }).then((saved) => {
                  popup.onCommit(saved);
                  setStack((current) => current.slice(0, -1));
                }).catch((reason) => setFormError(reason instanceof Error ? reason.message : "Save failed."));
              }}
              onCancel={() => setStack((current) => current.slice(0, -1))}
            />
          ) : null}
          {popup.kind === "pick" ? <Button type="button" variant="outline" onClick={() => openCreate(popup)}>Create</Button> : null}
          {popup.kind === "pick" ? <Button type="button" variant="danger" onClick={() => setStack((current) => current.slice(0, -1))}>Close</Button> : null}
        </div>
      ))}
    </>
  );

  function updateInline(detailId: string, index: number, fieldId: string, value: string) {
    setDetails((current) => ({
      ...current,
      [detailId]: (current[detailId] ?? []).map((row, rowIndex) => rowIndex === index ? { ...row, values: { ...row.values, [fieldId]: value } } : row)
    }));
  }

  function chooseLookup(field: RuntimeField) {
    const target = entities.find((item) => item.id === field.lookupEntityId);
    if (!target) return;
    const routeKey = target.routeKeys[0];
    if (!routeKey) return;
    void services.query(routeKey).then((rows) => {
      setStack((current) => [...current, {
        key: `popup-${++popupSequence}`,
        kind: "pick",
        title: target.name,
        entity: target,
        rows,
        search: "",
        onPick: (id) => setValues((currentValues) => ({ ...currentValues, [field.id]: id }))
      }]);
    }).catch((reason) => setFormError(reason instanceof Error ? reason.message : "The lookup could not be opened."));
  }

  function openCreate(popup: Extract<Popup, { kind: "pick" }>) {
    setStack((current) => [...current, {
      key: `popup-${++popupSequence}`,
      kind: "create",
      title: popup.entity.name,
      entity: popup.entity,
      onCommit: (saved) => {
        services.ensureLookup(popup.entity.id, popup.entity.fields[0]?.id ?? "");
        setStack((current) => current.map((item) => {
          if (item.key !== popup.key || item.kind !== "pick") return item;
          const rows = [saved, ...item.rows.filter((row) => row.id !== saved.id)];
          return { ...item, rows };
        }));
        const routeKey = popup.entity.routeKeys[0];
        if (routeKey) {
          void services.query(routeKey).then((rows) => {
            setStack((current) => current.map((item) => item.key === popup.key && item.kind === "pick" ? { ...item, rows } : item));
          }).catch(() => undefined);
        }
        popup.onPick(saved.id);
      }
    }]);
  }
}

function PickListView({
  entity,
  rows,
  search,
  onSearch,
  onPick
}: {
  entity: RuntimeEntity;
  rows: RuntimeRecord[];
  search: string;
  onSearch: (value: string) => void;
  onPick: (id: string) => void;
}) {
  const pageSize = Math.min(Math.max(rows.length, 1), 100);
  const filtered = useMemo(() => {
    try {
      return applyListQuery(entity, rows, { search, page: 1, pageSize });
    } catch {
      const needle = search.trim().toLowerCase();
      if (!needle) return { items: rows, total: rows.length };
      const items = rows.filter((row) => Object.values(row.values).some((value) => String(value ?? "").toLowerCase().includes(needle)));
      return { items, total: items.length };
    }
  }, [entity, rows, search, pageSize]);
  return (
    <ListViewEngine
      entity={entity}
      rows={filtered.items}
      total={filtered.total}
      page={1}
      pageSize={pageSize}
      search={search}
      sort=""
      direction="asc"
      filters={{}}
      selected={[]}
      status="ready"
      onSearch={onSearch}
      onSort={() => undefined}
      onFilter={() => undefined}
      onPage={() => undefined}
      onToggle={() => undefined}
      onToggleAll={() => undefined}
      onOpen={(_action, row) => onPick(row.id)}
      onUse={(row) => onPick(row.id)}
      onAction={() => undefined}
    />
  );
}

function FieldControl({ field, value, error, enabled, options, onChange, onChoose }: {
  field: RuntimeField;
  value: string;
  error?: string;
  enabled: boolean;
  options: RuntimeLookup[];
  onChange: (value: string) => void;
  onChoose?: () => void;
}) {
  const component = resolveFieldComponent(field.component);
  const required = field.required ? " *" : "";
  return (
    <label className="field">{field.label}{required}
      {field.description ? <span className="editor-hint">{field.description}</span> : null}
      {component === "multiline" ? <textarea value={value} disabled={!enabled} onChange={(event) => onChange(event.target.value)} /> : null}
      {component === "boolean" ? <input type="checkbox" checked={value === "true"} disabled={!enabled} onChange={(event) => onChange(event.target.checked ? "true" : "false")} /> : null}
      {component === "select" ? (
        <Select value={value} disabled={!enabled} onValueChange={onChange} aria-label={field.label}>
          <option value="">Select</option>
          {field.options.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
        </Select>
      ) : null}
      {component === "lookup" ? (
        <Lookup
          className="actions"
          aria-label={field.label}
          value={value}
          options={options}
          disabled={!enabled}
          invalid={Boolean(error)}
          onValueChange={onChange}
          chooseAction={enabled && onChoose ? <Button type="button" variant="outline" onClick={onChoose}>Choose</Button> : null}
        />
      ) : null}
      {component && component !== "multiline" && component !== "boolean" && component !== "select" && component !== "lookup" ? (
        <input type={component === "date" ? "date" : component === "number" || component === "decimal" ? "text" : "text"} inputMode={component === "number" || component === "decimal" ? "decimal" : undefined} value={value} disabled={!enabled} onChange={(event) => onChange(event.target.value)} />
      ) : null}
      {component === null ? <span role="alert">Unsupported field</span> : null}
      {error ? <span role="alert">{error}</span> : null}
    </label>
  );
}

function blankRow(entity: RuntimeEntity): DetailRow {
  return { id: "", version: 0, values: blankValues(entity), details: Object.fromEntries(entity.details.map((detail) => [detail.id, []])) };
}

function detailRecord(row: DetailRow): RuntimeRecord {
  const details: RuntimeRecord["details"] = {};
  for (const [key, rows] of Object.entries(row.details)) details[key] = rows.map(detailRecord);
  return { id: row.id, version: row.version, values: row.values, details };
}
