import { useEffect, useRef, useState, type FormEvent } from "react";
import { Plus } from "lucide-react";
import { formLabelTextStyle } from "../components/formLabelText";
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
  validateField,
  type FieldDraft
} from "./entityFieldState";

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
  const [editor, setEditor] = useState<{ mode: "create" | "edit"; entity: EntityForm | null } | null>(null);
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

  return <div>
    <div className="models-toolbar">
      <label style={formLabelTextStyle}>Select plugin
        <select aria-label="Select plugin" style={formLabelTextStyle} value={pluginId} onChange={event => setPluginId(event.target.value)} disabled={plugins.length === 0}>
          {plugins.length === 0 && <option style={formLabelTextStyle} value="">No plugins</option>}
          {plugins.map(plugin => <option style={formLabelTextStyle} key={plugin.pluginId} value={plugin.pluginId}>{plugin.name} · {plugin.pluginId}</option>)}
        </select>
      </label>
      <button className="primary" type="button" disabled={!selected} onClick={() => setEditor({ mode: "create", entity: null })}><Plus size={16} aria-hidden="true" /> New Entity</button>
    </div>
    {pluginLoad === "loading" && <p className="empty">Loading the plugin catalogue.</p>}
    {pluginLoad === "unavailable" && <p className="empty">EAOS.Host cannot be reached.</p>}
    {pluginLoad === "failed" && <p className="empty">The plugin catalogue could not be loaded.</p>}
    {pluginLoad === "ready" && plugins.length === 0 && <p className="empty">No plugin has been saved in the catalogue. Create one on the Plugins page.</p>}
    {selected && <p className="plugin-context">Plugin: {selected.name}</p>}
    {selected && entityLoad === "loading" && <p className="empty">Loading entities.</p>}
    {selected && entityLoad === "failed" && <StatusBanner tone="warning" message={entityError} />}
    {selected && entityLoad === "ready" && <div className="table-panel">
      <table className="entity-table">
        <thead>
          <tr><th>Entity Name</th><th>Entity Code</th><th>Definition ID</th><th>Fields</th><th>Actions</th></tr>
        </thead>
        <tbody>
          {entities.length === 0 && <tr><td colSpan={5} className="empty">This plugin does not own any entities.</td></tr>}
          {entities.map(entity => <tr key={entity.definitionId}>
            <td>{displayedEntityName(entity)}</td>
            <td><code>{entity.entityId}</code></td>
            <td><code>{entity.definitionId}</code></td>
            <td>{entity.fields.length}</td>
            <td className="row-actions">
              <button type="button" onClick={() => setEditor({ mode: "edit", entity: fromEntity(entity) })}>Edit {entity.entityId}</button>
              <button type="button" onClick={() => setPendingDelete(entity)}>Delete {entity.entityId}</button>
            </td>
          </tr>)}
        </tbody>
      </table>
    </div>}
    {editor && selected && <EntityDialog
      mode={editor.mode}
      plugin={selected}
      initial={editor.entity}
      existing={entities}
      busy={busy}
      diagnostics={diagnostics}
      onClose={() => setEditor(null)}
      onSave={async input => {
        const saved = await onSave(selected.pluginId, input);
        if (saved) {
          setEditor(null);
          setEntities(await onList(selected.pluginId));
        }
        return saved;
      }}
    />}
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

function EntityDialog({ mode, plugin, initial, existing, busy, diagnostics, onClose, onSave }: {
  mode: "create" | "edit";
  plugin: CataloguePlugin;
  initial: EntityForm | null;
  existing: AuthoringEntity[];
  busy: boolean;
  diagnostics: Array<{ code: string; path: string; message: string }>;
  onClose: () => void;
  onSave: (input: DefineEntityInput) => Promise<boolean>;
}) {
  const dialogRef = useDialogBehavior(onClose);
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
  const [issues, setIssues] = useState<string[]>([]);
  const [fieldEditor, setFieldEditor] = useState<{ index: number | null; field: FieldDraft } | null>(null);
  const [pendingField, setPendingField] = useState<number | null>(null);
  const title = mode === "create" ? "New Entity" : "Edit Entity";
  const namespace = form.namespace.trim() || plugin.pluginId;

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const nextIssues: string[] = [];
    const nameIssue = entityNameIssue(form.name);
    const descriptionIssue = entityDescriptionIssue(form.description);
    if (nameIssue)
      nextIssues.push(nameIssue);
    if (descriptionIssue)
      nextIssues.push(descriptionIssue);
    if (!isStableIdentifier(form.entityId))
      nextIssues.push("Entity code must be a stable identifier of 3 to 64 lowercase letters, digits, or hyphens.");
    if (!isStableIdentifier(form.definitionId))
      nextIssues.push("Definition id must be a stable identifier of 3 to 64 lowercase letters, digits, or hyphens.");
    if (mode === "create" && existing.some(entity => entity.entityId === form.entityId.trim()))
      nextIssues.push("An entity with this code already belongs to the plugin.");
    if (existing.some(entity => entity.definitionId === form.definitionId.trim() && entity.entityId !== form.entityId.trim()))
      nextIssues.push("Definition id already belongs to another entity of this plugin.");
    if (form.fields.length === 0)
      nextIssues.push("Add at least one field before saving the entity.");
    setIssues(nextIssues);
    if (nextIssues.length > 0)
      return;
    void onSave({
      name: form.name.trim(),
      description: form.description.trim(),
      definitionId: form.definitionId.trim(),
      entityId: form.entityId.trim(),
      pluginId: plugin.pluginId,
      schemaVersion: form.schemaVersion.trim() || "1.0.0",
      definitionVersion: form.definitionVersion.trim() || "1.0.0",
      fields: form.fields.map(toFieldInput)
    });
  }

  return <>
    <div className="modal-backdrop">
      <div className="modal workbench-modal entity-dialog" role="dialog" aria-modal="true" aria-labelledby="entity-dialog-title" ref={dialogRef}>
        <div className="modal-head">
          <div>
            <h2 id="entity-dialog-title">{title}</h2>
            <p>Owned by {plugin.name}. Properties, metadata, and fields stay in this form until you save the entity.</p>
          </div>
          <button className="icon-btn" type="button" onClick={onClose} aria-label={`Close ${title} dialog`}>Close</button>
        </div>
        <form onSubmit={submit}>
          {issues.length > 0 && <ul className="diagnostic-list" aria-label="Entity validation">{issues.map(issue => <li key={issue}>{issue}</li>)}</ul>}
          {diagnostics.length > 0 && <ul className="diagnostic-list" aria-label="Authoring diagnostics">{diagnostics.map(item => <li key={`${item.code}:${item.path}`}>{item.message}</li>)}</ul>}
          <section className="entity-section">
            <h3>Entity Properties</h3>
            <div className="form-grid">
              <label>Entity name<input aria-label="Entity name" value={form.name} onChange={event => setForm({ ...form, name: event.target.value })} /></label>
              <label>Entity code<input aria-label="Entity code" value={form.entityId} disabled={mode === "edit"} onChange={event => setForm({ ...form, entityId: event.target.value })} /></label>
              <label>Definition id<input aria-label="Definition id" value={form.definitionId} disabled={mode === "edit"} onChange={event => setForm({ ...form, definitionId: event.target.value })} /></label>
              <label className="full">Description<input aria-label="Description" value={form.description} onChange={event => setForm({ ...form, description: event.target.value })} /></label>
            </div>
            <p className="section-note">Entity name is the human-readable name. Entity code and definition id stay as entered. Renaming the entity does not change them.</p>
          </section>
          <section className="entity-section" aria-labelledby="entity-metadata-heading">
            <h3 id="entity-metadata-heading">Entity Metadata</h3>
            <p className="section-note">These values belong to the entity definition and are saved with the entity. This form does not execute metadata.</p>
            <div className="metadata-group">
              <h4>Advanced Metadata</h4>
              <div className="form-grid">
                <label>Schema version<input aria-label="Schema version" value={form.schemaVersion} onChange={event => setForm({ ...form, schemaVersion: event.target.value })} /></label>
                <label>Definition version<input aria-label="Definition version" value={form.definitionVersion} onChange={event => setForm({ ...form, definitionVersion: event.target.value })} /></label>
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
              <table>
                <thead>
                  <tr><th>Order</th><th>Field Name</th><th>Display Label</th><th>Data Type</th><th>Required</th><th>Actions</th></tr>
                </thead>
                <tbody>
                  {form.fields.length === 0 && <tr><td colSpan={6} className="empty">No fields yet.</td></tr>}
                  {form.fields.map((field, index) => <tr key={`${field.declarationId}:${field.fieldId}:${index}`}>
                    <td>{index + 1}</td>
                    <td><code>{field.fieldId}</code></td>
                    <td>{field.displayLabel}</td>
                    <td>{field.dataType}</td>
                    <td>{field.required ? "Yes" : "No"}</td>
                    <td className="row-actions">
                      <button type="button" title="Edit field" aria-label="Edit field" onClick={() => setFieldEditor({ index, field: { ...field } })}>Edit</button>
                      <button type="button" title="Clone field" aria-label="Clone field" onClick={() => setFieldEditor({ index: null, field: cloneField(field, form.fields) })}>Clone</button>
                      <button type="button" title="Delete field" aria-label="Delete field" onClick={() => setPendingField(index)}>Delete</button>
                    </td>
                  </tr>)}
                </tbody>
              </table>
            </div>
          </section>
          <EntityDesignPreview form={form} />
          <div className="modal-actions">
            <button className="secondary" type="button" onClick={onClose}>Cancel</button>
            <button className="primary" type="submit" disabled={busy}>Save Entity</button>
          </div>
        </form>
      </div>
    </div>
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
  const [issues, setIssues] = useState<string[]>([]);
  const incompatible = incompatibleFieldProperties(field);

  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    event.stopPropagation();
    const next = validateField(field, others);
    setIssues(next);
    if (next.length > 0)
      return;
    onSave(field);
  }

  return <div className="modal-backdrop stacked">
    <div className="modal workbench-modal field-dialog" role="dialog" aria-modal="true" aria-labelledby="field-dialog-title" ref={dialogRef}>
      <div className="modal-head">
        <div>
          <h2 id="field-dialog-title">{title}</h2>
          <p>Field and metadata changes stay in this popup until you save the field. Cancel discards only this popup.</p>
        </div>
        <button className="icon-btn" type="button" onClick={onCancel} aria-label={`Close ${title} dialog`}>Close</button>
      </div>
      <form onSubmit={save}>
        {issues.length > 0 && <ul className="diagnostic-list" aria-label="Field validation">{issues.map(issue => <li key={issue}>{issue}</li>)}</ul>}
        {incompatible.length > 0 && <div className="field-dialog-note">
          <p>The data type does not accept these current values:</p>
          <ul>{incompatible.map(issue => <li key={issue}>{issue}</li>)}</ul>
          <button className="secondary" type="button" onClick={() => setField(clearIncompatibleProperties(field))}>Clear incompatible values</button>
        </div>}
        <FieldMetadataSections field={field} onChange={setField} />
        <div className="modal-actions">
          <button className="secondary" type="button" onClick={onCancel}>Cancel</button>
          <button className="primary" type="submit" disabled={incompatible.length > 0}>Save Field</button>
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
      <table>
        <thead>
          <tr><th>Display label</th><th>Data type</th><th>Required</th></tr>
        </thead>
        <tbody>
          {form.fields.length === 0 && <tr><td colSpan={3} className="empty">No fields in the current form.</td></tr>}
          {form.fields.map((field, index) => <tr key={`${field.declarationId}:${field.fieldId}:${index}`}>
            <td>{field.displayLabel.trim() || "No display label"}</td>
            <td>{field.dataType}</td>
            <td>{field.required ? "Required" : "Optional"}</td>
          </tr>)}
        </tbody>
      </table>
    </div>
  </section>;
}

function FieldMetadataSections({ field, onChange }: { field: FieldDraft; onChange: (field: FieldDraft) => void }) {
  const profile = fieldMetadataProfile(field.dataType);
  return <div className="field-sections">
    <section className="entity-section" aria-labelledby="field-general-heading">
      <h3 id="field-general-heading">General</h3>
      <div className="form-grid">
        <label>Field name<input aria-label="Field name" value={field.fieldId} onChange={event => onChange({ ...field, fieldId: event.target.value })} /></label>
        <label>Declaration id<input aria-label="Declaration id" value={field.declarationId} onChange={event => onChange({ ...field, declarationId: event.target.value })} /></label>
        <label>Data type<select aria-label="Data type" value={field.dataType} onChange={event => onChange({ ...field, dataType: event.target.value })}>{fieldTypes.map(type => <option key={type}>{type}</option>)}</select></label>
      </div>
    </section>
    <section className="entity-section" aria-labelledby="field-display-heading">
      <h3 id="field-display-heading">Display</h3>
      <p className="section-note">Display label is the supported presentation value for this field. It is stored with the field and is not a layout engine.</p>
      <div className="form-grid">
        <label className="full">Display label<input aria-label="Display label" value={field.displayLabel} onChange={event => onChange({ ...field, displayLabel: event.target.value })} /></label>
      </div>
    </section>
    <section className="entity-section" aria-labelledby="field-validation-heading">
      <h3 id="field-validation-heading">Validation</h3>
      <div className="check-row-group">
        <StudioCheckbox label="Required" checked={field.required} onChange={required => onChange({ ...field, required })} />
        <StudioCheckbox label="Nullable" checked={field.nullable} onChange={nullable => onChange({ ...field, nullable })} />
      </div>
      <div className="form-grid">
        <label className="full">Default value<input aria-label="Default value" value={field.defaultDeclaration} onChange={event => onChange({ ...field, defaultDeclaration: event.target.value })} /></label>
        {profile.numeric && <>
          <label>Precision<input aria-label="Precision" value={field.precision} onChange={event => onChange({ ...field, precision: event.target.value })} /></label>
          <label>Scale<input aria-label="Scale" value={field.scale} onChange={event => onChange({ ...field, scale: event.target.value })} /></label>
          <label className="full">Rounding policy<select aria-label="Rounding policy" value={field.roundingPolicy} onChange={event => onChange({ ...field, roundingPolicy: event.target.value })}>
            <option value="">Server default</option>
            {roundingPolicies.map(policy => <option key={policy}>{policy}</option>)}
          </select></label>
        </>}
      </div>
      <p className="section-note">{profile.defaultGuidance}</p>
    </section>
    <section className="entity-section" aria-labelledby="field-behavior-heading">
      <h3 id="field-behavior-heading">Behavior</h3>
      <p className="section-note">These flags are stored on the field. Calculated and read-only together are rejected. Nothing here is executed.</p>
      <div className="check-row-group">
        <StudioCheckbox label="Calculated" checked={field.calculated} onChange={calculated => onChange({ ...field, calculated })} />
        <StudioCheckbox label="Read only" checked={field.readOnly} onChange={readOnly => onChange({ ...field, readOnly })} />
        {profile.financial && <StudioCheckbox label="Financial" checked={field.financial} onChange={financial => onChange({ ...field, financial })} />}
      </div>
    </section>
    <details className="advanced-metadata">
      <summary>Advanced Metadata</summary>
      <p>No additional advanced metadata is stored for {field.dataType}. Lookup, relationship, validation, calculation, and permission references exist on the field contract and are not persisted by the plugin entity document.</p>
    </details>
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
