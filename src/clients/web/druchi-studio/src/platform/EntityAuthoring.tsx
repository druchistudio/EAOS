import { useEffect, useRef, useState, type FormEvent } from "react";
import { Plus } from "lucide-react";
import { Button, DataTable } from "@eaos/ui";
import { formLabelTextStyle } from "../components/formLabelText";
import "./field-dialog.css";
import { DestructiveConfirmationDialog } from "../components/DestructiveConfirmationDialog";
import { useDialogBehavior } from "../components/dialogBehavior";
import { StatusBanner } from "../components/StatusBanner";
import { StudioCheckbox } from "../components/StudioCheckbox";
import type { AuthoringEntity, AuthoringField, CataloguePlugin, DefineEntityInput } from "./platformAuthoringApi";
import {
  blankField,
  clearIncompatibleProperties,
  cloneField,
  fieldMetadataProfile,
  fieldTypes,
  incompatibleFieldProperties,
  entityDescriptionIssue,
  entityNameIssue,
  isStableIdentifier,
  numericCustomizationFromSaved,
  numericScaleConstraint,
  supportedDefaultScale,
  validateField,
  withNumericDefaults,
  type FieldDraft,
  type NumericCustomization
} from "./entityFieldState";
import { StudioAuthoringWorkspace } from "./StudioAuthoringWorkspace";
import { launchStudioEntityAuthoring, subscribeStudioAuthoringSaved } from "./studioAuthoringLaunch";

type EntityLoad = "idle" | "loading" | "ready" | "unavailable" | "failed";

const roundingPolicies = ["ToEven", "AwayFromZero", "TowardZero", "TowardPositiveInfinity", "TowardNegativeInfinity"];

export function ModelsWorkspace({ plugins, pluginLoad, busy, diagnostics, onList, onSave, onDelete }: {
  plugins: CataloguePlugin[];
  pluginLoad: "idle" | "loading" | "ready" | "unavailable" | "failed";
  busy: boolean;
  diagnostics: Array<{ code: string; path: string; message: string }>;
  onList: (pluginId: string) => Promise<AuthoringEntity[]>;
  onSave: (pluginId: string, input: DefineEntityInput) => Promise<boolean>;
  onDelete: (pluginId: string, entityId: string) => Promise<boolean>;
}) {
  const [pluginId, setPluginId] = useState("");
  const [entities, setEntities] = useState<AuthoringEntity[]>([]);
  const [entityLoad, setEntityLoad] = useState<EntityLoad>("idle");
  const [entityError, setEntityError] = useState("");
  const [workspaceFallback, setWorkspaceFallback] = useState(false);
  const [pendingDelete, setPendingDelete] = useState<AuthoringEntity | null>(null);
  const selected = plugins.find(plugin => plugin.pluginId === pluginId) ?? null;
  const onListRef = useRef(onList);
  onListRef.current = onList;

  useEffect(() => {
    if (!pluginId && plugins.length > 0)
      setPluginId(plugins[0].pluginId);
    if (pluginId && plugins.length > 0 && !plugins.some(plugin => plugin.pluginId === pluginId))
      setPluginId(plugins[0].pluginId);
  }, [pluginId, plugins]);

  useEffect(() => {
    if (!pluginId) {
      setEntities([]);
      setEntityLoad("idle");
      return;
    }
    let cancelled = false;
    setEntityLoad("loading");
    setEntityError("");
    onListRef.current(pluginId)
      .then(items => {
        if (cancelled)
          return;
        setEntities(items);
        setEntityLoad("ready");
      })
      .catch(() => {
        if (cancelled)
          return;
        setEntities([]);
        setEntityLoad("failed");
        setEntityError("The entities for this plugin could not be loaded.");
      });
    return () => { cancelled = true; };
  }, [pluginId]);

  useEffect(() => subscribeStudioAuthoringSaved(() => {
    if (!pluginId) return;
    void onListRef.current(pluginId).then(items => {
      setEntities(items);
      setEntityLoad("ready");
      setEntityError("");
    }).catch(() => {
      setEntities([]);
      setEntityLoad("failed");
      setEntityError("The entities for this plugin could not be loaded.");
    });
  }), [pluginId]);

  async function openAuthoring(operation: "create" | "edit", entity?: AuthoringEntity) {
    if (!selected) return;
    const result = await launchStudioEntityAuthoring({
      operation,
      pluginId: selected.pluginId,
      authoredEntityId: entity?.entityId
    });
    if (result.container === "in-app-fallback")
      setWorkspaceFallback(true);
  }

  return <div>
    <div className="models-toolbar">
      <label style={formLabelTextStyle}>Select plugin
        <select aria-label="Select plugin" style={formLabelTextStyle} value={pluginId} onChange={event => setPluginId(event.target.value)} disabled={plugins.length === 0}>
          {plugins.length === 0 && <option style={formLabelTextStyle} value="">No plugins</option>}
          {plugins.map(plugin => <option style={formLabelTextStyle} key={plugin.pluginId} value={plugin.pluginId}>{plugin.name} · {plugin.pluginId}</option>)}
        </select>
      </label>
      <button className="primary" type="button" disabled={!selected} onClick={() => void openAuthoring("create")}><Plus size={16} aria-hidden="true" /> New Entity</button>
    </div>
    {pluginLoad === "loading" && <p className="empty">Loading the plugin catalogue.</p>}
    {pluginLoad === "unavailable" && <p className="empty">EAOS.Host cannot be reached.</p>}
    {pluginLoad === "failed" && <p className="empty">The plugin catalogue could not be loaded.</p>}
    {pluginLoad === "ready" && plugins.length === 0 && <p className="empty">No plugin has been saved in the catalogue. Create one on the Plugins page.</p>}
    {selected && <p className="plugin-context">Plugin: {selected.name}</p>}
    {selected && selected.supportedApplications.length > 0 && <p className="plugin-context">Applications: {selected.supportedApplications.map(item => item.applicationId).join(", ")}</p>}
    {selected?.ownershipNote && <p className="plugin-context">{selected.ownershipNote}</p>}
    {selected && entityLoad === "loading" && <p className="empty">Loading entities.</p>}
    {selected && entityLoad === "failed" && <StatusBanner tone="warning" message={entityError} />}
    {selected && entityLoad === "ready" && <div className="table-panel">
      <DataTable
        label="Entities"
        className="entity-table"
        data={entities}
        getRowId={(entity) => entity.definitionId}
        enableGlobalFilter={false}
        showPagination={false}
        empty="This plugin does not own any entities."
        columns={[
          { id: "name", header: "Entity Name", cell: ({ row }) => displayedEntityName(row) },
          { id: "code", header: "Entity Code", cell: ({ row }) => <code>{row.entityId}</code> },
          { id: "definition", header: "Definition ID", cell: ({ row }) => <code>{row.definitionId}</code> },
          { id: "fields", header: "Fields", accessor: (row) => row.fields.length },
          { id: "actions", header: "Actions", cell: ({ row }) => <div className="row-actions">
            <Button type="button" onClick={() => void openAuthoring("edit", row)} aria-label={`Edit ${row.entityId}`}>Edit</Button>
            <Button type="button" action="delete" onClick={() => setPendingDelete(row)} aria-label={`Delete ${row.entityId}`}>Delete</Button>
          </div> }
        ]}
      />
    </div>}
    {workspaceFallback && <StudioAuthoringWorkspace plugins={plugins} busy={busy} diagnostics={diagnostics} onList={onList} onSave={onSave} />}
    {pendingDelete && <DestructiveConfirmationDialog
      title="Delete Entity"
      warning="This removes the entity and its fields from the owning plugin. The change is saved immediately."
      targetLabel="Entity to delete"
      targetName={pendingDelete.entityId}
      instruction="Type the entity code to confirm"
      expectedValue={pendingDelete.entityId}
      confirmLabel="Delete Entity"
      placeholder="Enter entity code"
      inputLabel="Confirm entity code"
      closeLabel="Close delete entity dialog"
      busy={busy}
      onCancel={() => setPendingDelete(null)}
      onConfirm={() => {
        void onDelete(pendingDelete.pluginId, pendingDelete.entityId).then(async deleted => {
          if (!deleted)
            return;
          setPendingDelete(null);
          setEntities(await onList(pendingDelete.pluginId));
        });
      }}
    />}
  </div>;
}

/** Legacy `/metadata` route. Authoring lives in Models. This notice does not load or change entity documents. */
export function MetadataWorkspace({ onOpenModels }: { onOpenModels?: () => void }) {
  return <div className="panel">
    <div className="panel-head"><div>
      <h3>Metadata authoring has moved</h3>
      <p>Entity and field metadata are authored in Models, on the plugin-owned entity that owns them. Nothing here is executed.</p>
    </div></div>
    <p className="section-note">This address stays available so an existing link, refresh, or browser history entry still opens Studio. Saved metadata is left where it is. Open Models to view or edit it.</p>
    <button className="primary" type="button" onClick={() => onOpenModels?.()}>Open Models</button>
  </div>;
}

interface EntityForm {
  name: string;
  description: string;
  definitionId: string;
  entityId: string;
  namespace: string;
  schemaVersion: string;
  definitionVersion: string;
  fields: FieldDraft[];
}

export function entityFormFromRecord(entity: AuthoringEntity): EntityForm {
  return fromEntity(entity);
}

function displayedEntityName(entity: AuthoringEntity) {
  const name = entity.name?.trim();
  return name ? name : entity.entityId;
}

function fromEntity(entity: AuthoringEntity): EntityForm {
  return {
    name: entity.name?.trim() ?? "",
    description: entity.description?.trim() ?? "",
    definitionId: entity.definitionId,
    entityId: entity.entityId,
    namespace: entity.namespace,
    schemaVersion: entity.schemaVersion,
    definitionVersion: entity.definitionVersion,
    fields: entity.fields.map(fromField)
  };
}

function fromField(field: AuthoringField): FieldDraft {
  return {
    declarationId: field.declarationId,
    fieldId: field.fieldId,
    displayLabel: field.displayLabel,
    dataType: field.dataType,
    required: field.required,
    nullable: field.nullable,
    financial: field.financial,
    defaultDeclaration: field.defaultDeclaration ?? "",
    calculated: field.calculated ?? false,
    readOnly: field.readOnly ?? false,
    precision: field.precision == null ? "" : String(field.precision),
    scale: field.scale == null ? "" : String(field.scale),
    roundingPolicy: field.roundingPolicy ?? ""
  };
}

export type AuthoringCommitResult = { ok: false } | { ok: true; entityId: string };

export function EntityAuthoringForm({ mode, plugin, initial, existing, busy, diagnostics, onSave, onDirty, onDisplayName, onBindSubmit, onWorkspaceSave }: {
  mode: "create" | "edit";
  plugin: CataloguePlugin;
  initial: EntityForm | null;
  existing: AuthoringEntity[];
  busy: boolean;
  diagnostics: Array<{ code: string; path: string; message: string }>;
  onSave: (input: DefineEntityInput) => Promise<boolean>;
  onDirty?: () => void;
  onDisplayName?: (name: string) => void;
  onClose?: () => void;
  onBindSubmit?: (submit: () => Promise<AuthoringCommitResult>) => void;
  onWorkspaceSave?: () => void;
}) {
  const [form, setForm] = useState<EntityForm>(initial ?? {
    name: "",
    description: "",
    definitionId: "",
    entityId: "",
    namespace: "",
    schemaVersion: "1.0.0",
    definitionVersion: "1.0.0",
    fields: []
  });
  const [persistedId, setPersistedId] = useState(mode === "edit" ? initial?.entityId ?? "" : "");
  const persistedName = useRef(initial?.name ?? "");
  const [issues, setIssues] = useState<string[]>([]);
  const [fieldEditor, setFieldEditor] = useState<{ index: number | null; field: FieldDraft } | null>(null);
  const [pendingField, setPendingField] = useState<number | null>(null);
  const title = mode === "create" && !persistedId ? "New Entity" : "Edit Entity";
  const namespace = form.namespace.trim() || plugin.pluginId;
  const identityLocked = mode === "edit" || persistedId.length > 0;
  const formRef = useRef(form);
  formRef.current = form;

  function editForm(next: EntityForm) {
    setForm(next);
    onDirty?.();
  }

  async function commit(): Promise<AuthoringCommitResult> {
    const current = formRef.current;
    const nextIssues: string[] = [];
    const nameIssue = entityNameIssue(current.name);
    const descriptionIssue = entityDescriptionIssue(current.description);
    if (nameIssue)
      nextIssues.push(nameIssue);
    if (descriptionIssue)
      nextIssues.push(descriptionIssue);
    if (!isStableIdentifier(current.entityId))
      nextIssues.push("Entity code must be a stable identifier of 3 to 64 lowercase letters, digits, or hyphens.");
    if (!isStableIdentifier(current.definitionId))
      nextIssues.push("Definition id must be a stable identifier of 3 to 64 lowercase letters, digits, or hyphens.");
    const entityId = current.entityId.trim();
    if (existing.some(entity => entity.entityId === entityId && entity.entityId !== persistedId))
      nextIssues.push("An entity with this code already belongs to the plugin.");
    if (existing.some(entity => entity.definitionId === current.definitionId.trim() && entity.entityId !== entityId))
      nextIssues.push("Definition id already belongs to another entity of this plugin.");
    if (current.fields.length === 0)
      nextIssues.push("Add at least one field before saving the entity.");
    setIssues(nextIssues);
    if (nextIssues.length > 0)
      return { ok: false };
    const saved = await onSave({
      name: current.name.trim(),
      description: current.description.trim(),
      definitionId: current.definitionId.trim(),
      entityId,
      pluginId: plugin.pluginId,
      schemaVersion: current.schemaVersion.trim() || "1.0.0",
      definitionVersion: current.definitionVersion.trim() || "1.0.0",
      fields: current.fields.map(toFieldInput)
    });
    if (!saved)
      return { ok: false };
    setPersistedId(entityId);
    return { ok: true, entityId };
  }

  useEffect(() => {
    if (!onDisplayName) return;
    onDisplayName(mode === "create" ? form.name : persistedName.current);
  }, [form.name, mode, onDisplayName]);

  const commitRef = useRef(commit);
  commitRef.current = commit;
  useEffect(() => {
    onBindSubmit?.(() => commitRef.current());
  }, [onBindSubmit]);

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (onWorkspaceSave) {
      onWorkspaceSave();
      return;
    }
    void commit();
  }

  return <>
    <form aria-label={title} onSubmit={submit}>
          {issues.length > 0 && <ul className="diagnostic-list" aria-label="Entity validation">{issues.map(issue => <li key={issue}>{issue}</li>)}</ul>}
          {diagnostics.length > 0 && <ul className="diagnostic-list" aria-label="Authoring diagnostics">{diagnostics.map(item => <li key={`${item.code}:${item.path}`}>{item.message}</li>)}</ul>}
          <section className="entity-section">
            <h3>Entity Properties</h3>
            <div className="form-grid">
              <label>Entity name<input aria-label="Entity name" value={form.name} onChange={event => editForm({ ...form, name: event.target.value })} /></label>
              <label>Entity code<input aria-label="Entity code" value={form.entityId} disabled={identityLocked} onChange={event => editForm({ ...form, entityId: event.target.value })} /></label>
              <label>Definition id<input aria-label="Definition id" value={form.definitionId} disabled={identityLocked} onChange={event => editForm({ ...form, definitionId: event.target.value })} /></label>
              <label className="full">Description<input aria-label="Description" value={form.description} onChange={event => editForm({ ...form, description: event.target.value })} /></label>
            </div>
            <p className="section-note">Entity name is the human-readable name. Entity code and definition id stay as entered. Renaming the entity does not change them.</p>
          </section>
          <section className="entity-section" aria-labelledby="entity-metadata-heading">
            <h3 id="entity-metadata-heading">Entity Metadata</h3>
            <p className="section-note">These values belong to the entity definition and are saved with the entity. This form does not execute metadata.</p>
            <div className="metadata-group">
              <h4>Advanced Metadata</h4>
              <div className="form-grid">
                <label>Schema version<input aria-label="Schema version" value={form.schemaVersion} onChange={event => editForm({ ...form, schemaVersion: event.target.value })} /></label>
                <label>Definition version<input aria-label="Definition version" value={form.definitionVersion} onChange={event => editForm({ ...form, definitionVersion: event.target.value })} /></label>
                <label>Namespace<input aria-label="Entity namespace" value={namespace} disabled /></label>
                <label>Owning plugin<input aria-label="Owning plugin" value={plugin.pluginId} disabled /></label>
              </div>
              <p className="section-note">Namespace and owning plugin are derived from the plugin that owns the entity. The host rejects a different namespace. Schema version must stay inside that plugin&apos;s schema compatibility.</p>
            </div>
            <details className="advanced-metadata">
              <summary>Metadata contract members that are not authored here</summary>
              <p>Display and presentation, entity behavior, search and listing, and access or visibility have no stored authoring properties on the plugin entity document. Relationships, lookups, validations, calculations, permissions, presentation declarations, and workflow stay empty on save. They are not executed, and these settings do not grant access.</p>
            </details>
          </section>
          <section className="entity-section fields">
            <div className="panel-head">
              <div><h3>Entity Fields</h3><p>Add, edit, clone, and delete fields here. They are saved with the entity.</p></div>
              <button className="secondary" type="button" onClick={() => setFieldEditor({ index: null, field: blankField() })}>Add Field</button>
            </div>
            <div className="table-panel">
              <DataTable
                label="Entity fields"
                data={form.fields}
                getRowId={(field, index) => `${field.declarationId}:${field.fieldId}:${index}`}
                enableGlobalFilter={false}
                showPagination={false}
                empty="No fields yet."
                columns={[
                  { id: "order", header: "Order", cell: ({ rowId }) => Number(rowId.split(":").at(-1)) + 1 },
                  { id: "name", header: "Field Name", cell: ({ row }) => <code>{row.fieldId}</code> },
                  { id: "label", header: "Display Label", accessor: (row) => row.displayLabel },
                  { id: "type", header: "Data Type", accessor: (row) => row.dataType },
                  { id: "required", header: "Required", accessor: (row) => row.required ? "Yes" : "No" },
                  { id: "actions", header: "Actions", cell: ({ row, rowId }) => {
                    const index = Number(rowId.split(":").at(-1));
                    return <div className="row-actions">
                      <Button type="button" title="Edit field" aria-label="Edit field" onClick={() => setFieldEditor({ index, field: { ...row } })}>Edit</Button>
                      <Button type="button" variant="outline" title="Clone field" aria-label="Clone field" onClick={() => setFieldEditor({ index: null, field: cloneField(row, form.fields) })}>Clone</Button>
                      <Button type="button" action="delete" title="Delete field" aria-label="Delete field" onClick={() => setPendingField(index)}>Delete</Button>
                    </div>;
                  } }
                ]}
              />
            </div>
          </section>
          <EntityDesignPreview form={form} />
        </form>
    {fieldEditor && <FieldDialog
      initial={fieldEditor.field}
      title={fieldEditor.index === null ? "Add Field" : "Edit Field"}
      others={form.fields.filter((_, index) => index !== fieldEditor.index)}
      onCancel={() => setFieldEditor(null)}
      onSave={field => {
        setForm(current => {
          if (fieldEditor.index === null)
            return { ...current, fields: [...current.fields, field] };
          return { ...current, fields: current.fields.map((item, index) => index === fieldEditor.index ? field : item) };
        });
        onDirty?.();
        setFieldEditor(null);
      }}
    />}
    {pendingField !== null && <DestructiveConfirmationDialog
      title="Delete Field"
      warning="This removes the field from the entity form. The entity is not saved until you choose Save Entity."
      targetLabel="Field to delete"
      targetName={form.fields[pendingField]?.fieldId || "this field"}
      instruction="Type the field name to confirm"
      expectedValue={form.fields[pendingField]?.fieldId || ""}
      confirmLabel="Delete Field"
      placeholder="Enter field name"
      inputLabel="Confirm field name"
      closeLabel="Close delete field dialog"
      onCancel={() => setPendingField(null)}
      onConfirm={() => {
        setForm(current => ({ ...current, fields: current.fields.filter((_, index) => index !== pendingField) }));
        onDirty?.();
        setPendingField(null);
      }}
    />}
  </>;
}

function FieldDialog({ initial, title, others, onCancel, onSave }: {
  initial: FieldDraft;
  title: string;
  others: FieldDraft[];
  onCancel: () => void;
  onSave: (field: FieldDraft) => void;
}) {
  const dialogRef = useDialogBehavior(onCancel);
  const [field, setField] = useState<FieldDraft>(initial);
  const [customization, setCustomization] = useState<NumericCustomization>(() => numericCustomizationFromSaved(initial));
  const [issues, setIssues] = useState<string[]>([]);
  const incompatible = incompatibleFieldProperties(field);
  const identity = field.displayLabel.trim() || field.fieldId.trim();

  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    event.stopPropagation();
    const next = validateField(field, others);
    setIssues(next);
    if (next.length > 0)
      return;
    onSave(field);
  }

  return <div className="modal-backdrop stacked field-dialog-layer">
    <div className="modal workbench-modal field-dialog" role="dialog" aria-modal="true" aria-labelledby="field-dialog-title" ref={dialogRef}>
      <div className="modal-head">
        <div>
          <h2 id="field-dialog-title">{title}</h2>
          <p>{identity ? `${identity}. ` : ""}Cancel discards only this popup.</p>
        </div>
      </div>
      <form className="field-dialog-form" onSubmit={save}>
        <div className="field-dialog-body">
          {issues.length > 0 && <ul className="diagnostic-list" aria-label="Field validation">{issues.map(issue => <li key={issue}>{issue}</li>)}</ul>}
          {incompatible.length > 0 && <div className="field-dialog-note">
            <p>The data type does not accept these current values:</p>
            <ul>{incompatible.map(issue => <li key={issue}>{issue}</li>)}</ul>
            <button className="secondary" type="button" onClick={() => {
              setCustomization({ precision: false, scale: false });
              setField(clearIncompatibleProperties(field));
            }}>Clear incompatible values</button>
          </div>}
          <FieldMetadataSections
            field={field}
            customization={customization}
            onChange={setField}
            onTypeChange={dataType => setField(current => withNumericDefaults({ ...current, dataType }, customization))}
            onPrecisionChange={precision => {
              setCustomization(current => ({ ...current, precision: true }));
              setField(current => {
                const next = { ...current, precision };
                if (!customization.scale) {
                  const parsed = Number(precision);
                  if (Number.isInteger(parsed) && parsed >= 1)
                    next.scale = String(supportedDefaultScale(parsed));
                }
                return next;
              });
            }}
            onScaleChange={scale => {
              setCustomization(current => ({ ...current, scale: true }));
              setField(current => ({ ...current, scale }));
            }}
          />
        </div>
        <div className="modal-actions">
          <Button variant="danger" type="button" onClick={onCancel}>Cancel</Button>
          <Button variant="success" type="submit" disabled={incompatible.length > 0}>Save Field</Button>
        </div>
      </form>
    </div>
  </div>;
}

function EntityDesignPreview({ form }: { form: EntityForm }) {
  return <section className="entity-section entity-preview" aria-label="Entity design preview">
    <h3>Preview</h3>
    <p className="entity-preview-notice">Design-time preview of this form, including unsaved changes. This is not Metadata Engine execution. Calculations, workflows, and projections are not run.</p>
    <h4>{form.name.trim() || "Untitled entity"}</h4>
    <p>{form.description.trim() || "No description"}</p>
    <p className="section-note">Display labels below are the supported field display metadata.</p>
    <div className="table-panel">
      <DataTable
        label="Entity design preview"
        data={form.fields}
        getRowId={(field, index) => `${field.declarationId}:${field.fieldId}:${index}`}
        enableGlobalFilter={false}
        showPagination={false}
        empty="No fields in the current form."
        columns={[
          { id: "label", header: "Display label", cell: ({ row }) => row.displayLabel.trim() || "No display label" },
          { id: "type", header: "Data type", accessor: (row) => row.dataType },
          { id: "required", header: "Required", accessor: (row) => row.required ? "Required" : "Optional" }
        ]}
      />
    </div>
  </section>;
}

function FieldMetadataSections({ field, customization, onChange, onTypeChange, onPrecisionChange, onScaleChange }: {
  field: FieldDraft;
  customization: NumericCustomization;
  onChange: (field: FieldDraft) => void;
  onTypeChange: (dataType: string) => void;
  onPrecisionChange: (precision: string) => void;
  onScaleChange: (scale: string) => void;
}) {
  const profile = fieldMetadataProfile(field.dataType);
  const scaleConstraint = numericScaleConstraint(field, customization);
  return <div className="field-sections">
    <section className="entity-section field-group" aria-labelledby="field-general-heading">
      <h3 id="field-general-heading">General</h3>
      <div className="form-grid">
        <label>Field name<input aria-label="Field name" value={field.fieldId} onChange={event => onChange({ ...field, fieldId: event.target.value })} /></label>
        <label>Display label<input aria-label="Display label" value={field.displayLabel} onChange={event => onChange({ ...field, displayLabel: event.target.value })} /></label>
        <label>Data type<select aria-label="Data type" value={field.dataType} onChange={event => onTypeChange(event.target.value)}>{fieldTypes.map(type => <option key={type}>{type}</option>)}</select></label>
        <label>Default value<input aria-label="Default value" value={field.defaultDeclaration} onChange={event => onChange({ ...field, defaultDeclaration: event.target.value })} /></label>
        {profile.numeric && <>
          <label>Precision<input aria-label="Precision" inputMode="numeric" value={field.precision} onChange={event => onPrecisionChange(event.target.value)} /></label>
          <label>Scale<input aria-label="Scale" inputMode="numeric" value={field.scale} onChange={event => onScaleChange(event.target.value)} /></label>
          <label className="full">Rounding policy<select aria-label="Rounding policy" value={field.roundingPolicy} onChange={event => onChange({ ...field, roundingPolicy: event.target.value })}>
            <option value="">Server default</option>
            {roundingPolicies.map(policy => <option key={policy}>{policy}</option>)}
          </select></label>
        </>}
      </div>
      <div className="check-row-group">
        <StudioCheckbox label="Required" checked={field.required} onChange={required => onChange({ ...field, required })} />
        <StudioCheckbox label="Nullable" checked={field.nullable} onChange={nullable => onChange({ ...field, nullable })} />
        {profile.financial && <StudioCheckbox label="Financial" checked={field.financial} onChange={financial => onChange({ ...field, financial })} />}
      </div>
      <p className="section-note">{profile.defaultGuidance}</p>
      {profile.maximumPrecision != null && <p className="section-note">Decimal precision supports 1 through {profile.maximumPrecision} digits. Default scale is 6 and cannot exceed precision.</p>}
      {scaleConstraint && <p className="section-note">{scaleConstraint}</p>}
    </section>
    <section className="entity-section field-group" aria-labelledby="field-validation-heading">
      <h3 id="field-validation-heading">Validation</h3>
      <p className="section-note">Required is stored on the field and is edited under General. Minimum length, maximum length, minimum value, maximum value, range, pattern, unique, and validation references are defined on the metadata contract and are not persisted by this editor.</p>
    </section>
    <section className="entity-section field-group" aria-labelledby="field-display-heading">
      <h3 id="field-display-heading">Display</h3>
      <p className="section-note">Display label is stored with the field and is edited under General. Placeholder, tooltip, display format, prefix, suffix, alignment, and width are not stored on the plugin entity field.</p>
    </section>
    <section className="entity-section field-group" aria-labelledby="field-behavior-heading">
      <h3 id="field-behavior-heading">Behavior</h3>
      <div className="check-row-group">
        <StudioCheckbox label="Calculated" checked={field.calculated} onChange={calculated => onChange({ ...field, calculated })} />
        <StudioCheckbox label="Read only" checked={field.readOnly} onChange={readOnly => onChange({ ...field, readOnly })} />
      </div>
      <p className="section-note">Calculated and read-only together are rejected. Calculation declarations, visibility, and other interaction settings are not persisted here.</p>
    </section>
    <section className="entity-section field-group field-group-wide" aria-labelledby="field-advanced-heading">
      <h3 id="field-advanced-heading">Advanced Metadata</h3>
      <div className="form-grid">
        <label>Declaration id<input aria-label="Declaration id" value={field.declarationId} onChange={event => onChange({ ...field, declarationId: event.target.value })} /></label>
      </div>
      <p className="section-note">Declaration id identifies this field declaration. Lookup, relationship, spatial, storage, synchronization, security, and permission references exist on the field contract and are not persisted by the plugin entity document. Float, Double, Time, Longitude, Latitude, and Spatial are catalog types that this editor does not author. Definition and version belong to the entity.</p>
    </section>
  </div>;
}

function toFieldInput(field: FieldDraft): DefineEntityInput["fields"][number] {
  const precision = field.precision.trim() ? Number(field.precision) : undefined;
  const scale = field.scale.trim() ? Number(field.scale) : undefined;
  return {
    declarationId: field.declarationId.trim(),
    fieldId: field.fieldId.trim(),
    displayLabel: field.displayLabel.trim(),
    dataType: field.dataType,
    required: field.required,
    nullable: field.nullable,
    financial: field.dataType === "Decimal" && field.financial,
    defaultDeclaration: field.defaultDeclaration.trim() || undefined,
    calculated: field.calculated,
    readOnly: field.readOnly,
    precision: field.dataType === "Decimal" ? precision : undefined,
    scale: field.dataType === "Decimal" ? scale : undefined,
    roundingPolicy: field.dataType === "Decimal" && field.roundingPolicy.trim() ? field.roundingPolicy.trim() : undefined
  };
}
