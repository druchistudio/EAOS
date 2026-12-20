import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { isRequestCancelled } from "@eaos/api-client";
import { Plus } from "lucide-react";
import { Button, DataTable } from "@eaos/ui";
import { DestructiveConfirmationDialog } from "../components/DestructiveConfirmationDialog";
import { useDialogBehavior } from "../components/dialogBehavior";
import { StatusBanner } from "../components/StatusBanner";
import { MetadataWorkspace, ModelsWorkspace } from "./EntityAuthoring";
import {
  clearSelectedApplicationId,
  hostConfigurationMessage,
  readSelectedApplicationId,
  resolveEaosHostConfig,
  studioHostConfig,
  writeSelectedApplicationId
} from "./eaosHostConfig";
import { createCatalogueModelApi } from "./catalogueModelApi";
import {
  authoringErrorLines,
  classifyAuthoringFailure,
  createPlatformAuthoringApi,
  type AuthoringDraft,
  type AuthoringPreview,
  type CataloguePlugin,
  type DefineEntityInput,
  type SupportedApplication,
  type UpsertPluginInput
} from "./platformAuthoringApi";

type DraftLoad = "loading" | "ready" | "unavailable" | "failed" | "invalid";
type PluginLoad = "idle" | "loading" | "ready" | "unavailable" | "failed";

export type WorkbenchSection = "Applications" | "Plugins" | "Models" | "Metadata" | "Preview";

const catalogueSections: WorkbenchSection[] = ["Applications", "Plugins"];

interface Diagnostic {
  code: string;
  path: string;
  message: string;
}

interface PluginFormState {
  pluginId: string;
  pluginCode: string;
  name: string;
  description: string;
  publisherId: string;
  version: string;
  contractCompatibility: string;
  schemaCompatibility: string;
  supportedApplications: SupportedApplication[];
  dependencies: string;
  declaredCapabilities: string;
  requiredCapabilities: string;
  databaseRequirements: string;
}

export function PlatformWorkbench({ section, hostUrl, reconnectDelayMs = 2000, onOpenModels }: {
  section: WorkbenchSection;
  hostUrl?: string;
  reconnectDelayMs?: number;
  onOpenModels?: () => void;
}) {
  const hostConfig = hostUrl === undefined ? studioHostConfig() : resolveEaosHostConfig(hostUrl, "");
  const baseUrl = hostConfig.baseUrl;
  const [drafts, setDrafts] = useState<AuthoringDraft[]>([]);
  const [draft, setDraft] = useState<AuthoringDraft | null>(null);
  const [draftLoad, setDraftLoad] = useState<DraftLoad>(baseUrl ? "loading" : "ready");
  const [plugins, setPlugins] = useState<CataloguePlugin[]>([]);
  const [cataloguePlugins, setCataloguePlugins] = useState<CataloguePlugin[]>([]);
  const [cataloguePluginLoad, setCataloguePluginLoad] = useState<PluginLoad>("idle");
  const [pluginLoad, setPluginLoad] = useState<PluginLoad>("idle");
  const [catalogueStamp, setCatalogueStamp] = useState(0);
  const [preview, setPreview] = useState<AuthoringPreview | null>(null);
  const [notice, setNotice] = useState("");
  const [activity, setActivity] = useState("");
  const [diagnostics, setDiagnostics] = useState<Diagnostic[]>([]);
  const [busy, setBusy] = useState(false);
  const draftsLoaded = useRef(false);
  const reconnecting = useRef(false);
  const sectionRef = useRef(section);
  sectionRef.current = section;
  const [hostAttempt, setHostAttempt] = useState(0);
  const [createOpen, setCreateOpen] = useState(false);
  const [applicationDialog, setApplicationDialog] = useState(false);
  const selectionCleared = useRef(false);
  const retryTimer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);

  useEffect(() => () => clearTimeout(retryTimer.current), []);

  function scheduleReconnect() {
    clearTimeout(retryTimer.current);
    reconnecting.current = true;
    retryTimer.current = setTimeout(() => setHostAttempt(value => value + 1), reconnectDelayMs);
  }

  function beginLoad(markLoading: boolean) {
    if (!markLoading)
      return;
    setDraftLoad("loading");
    setDiagnostics(current => current.filter(item => item.code !== "NETWORK_FAILURE"));
  }

  useEffect(() => {
    if (!baseUrl)
      return;
    const controller = new AbortController();
    const api = createPlatformAuthoringApi(baseUrl);
    beginLoad(!draftsLoaded.current || reconnecting.current);
    api.list(controller.signal)
      .then(response => {
        const items = readDraftItems(response.body);
        if (!items) {
          if (!draftsLoaded.current) {
            setDrafts([]);
            setDraft(null);
          }
          setDraftLoad("invalid");
          if (sectionRef.current === "Applications" || sectionRef.current === "Preview")
            setDiagnostics([{ code: "INVALID_DRAFT", path: "applications", message: "EAOS.Host returned an application draft response that could not be read." }]);
          return;
        }
        setDrafts(items);
        const storage = browserSession();
        const suppressSingle = selectionCleared.current;
        selectionCleared.current = false;
        const selectedId = readSelectedApplicationId(storage);
        const explicit = items.find(item => item.applicationId === selectedId);
        const match = explicit ?? (!suppressSingle && items.length === 1 ? items[0] : undefined);
        setDraft(match ?? null);
        if (match)
          writeSelectedApplicationId(storage, match.applicationId);
        else if (selectedId)
          clearSelectedApplicationId(storage);
        draftsLoaded.current = true;
        reconnecting.current = false;
        setDraftLoad("ready");
        setDiagnostics(current => current.filter(item => item.code !== "NETWORK_FAILURE"));
      })
      .catch(error => {
        if (isRequestCancelled(error))
          return;
        if (!draftsLoaded.current) {
          setDrafts([]);
          setDraft(null);
        }
        const failure = classifyAuthoringFailure(error);
        if (failure.kind !== "unavailable")
          reconnecting.current = false;
        setDraftLoad(failure.kind === "unavailable" ? "unavailable" : "failed");
        if (sectionRef.current === "Applications" || sectionRef.current === "Preview")
          setDiagnostics(authoringErrorLines(error));
        if (failure.kind === "unavailable")
          scheduleReconnect();
      });
    return () => controller.abort();
  }, [baseUrl, draft?.revision, hostAttempt]);

  useEffect(() => {
    if (!baseUrl || !catalogueSections.includes(section))
      return;
    const controller = new AbortController();
    const api = createPlatformAuthoringApi(baseUrl);
    setPluginLoad("loading");
    if (reconnecting.current)
      setDiagnostics(current => current.filter(item => item.code !== "NETWORK_FAILURE"));
    const request = section === "Applications" && draft
      ? api.listAvailablePlugins(draft.applicationId, controller.signal)
      : api.listPlugins(controller.signal);
    request
      .then(response => {
        if (!Array.isArray(response.body?.items)) {
          setPluginLoad("failed");
          setDiagnostics([{ code: "INVALID_PLUGIN_CATALOGUE", path: "plugins", message: "EAOS.Host returned a plugin catalogue response that could not be read." }]);
          return;
        }
        setPlugins(response.body.items);
        setPluginLoad("ready");
        setDiagnostics(current => current.filter(item => item.code !== "NETWORK_FAILURE"));
      })
      .catch(error => {
        if (isRequestCancelled(error))
          return;
        const failure = classifyAuthoringFailure(error);
        setPluginLoad(failure.kind === "unavailable" ? "unavailable" : "failed");
        setDiagnostics(authoringErrorLines(error));
        if (failure.kind === "unavailable")
          scheduleReconnect();
      });
    return () => controller.abort();
  }, [baseUrl, section, catalogueStamp, hostAttempt, draft?.applicationId, draft?.revision]);

  useEffect(() => {
    if (!baseUrl || section !== "Models")
      return;
    const controller = new AbortController();
    setCataloguePluginLoad("loading");
    createCatalogueModelApi(baseUrl).listPlugins(controller.signal)
      .then(response => {
        setCataloguePlugins(response.body.items);
        setCataloguePluginLoad("ready");
      })
      .catch(error => {
        if (isRequestCancelled(error))
          return;
        const failure = classifyAuthoringFailure(error);
        setCataloguePlugins([]);
        setCataloguePluginLoad(failure.kind === "unavailable" ? "unavailable" : "failed");
        setDiagnostics(authoringErrorLines(error));
      });
    return () => controller.abort();
  }, [baseUrl, section, hostAttempt]);

  useEffect(() => {
    if (section !== "Preview" || !baseUrl || !draft)
      return;
    const controller = new AbortController();
    const api = createPlatformAuthoringApi(baseUrl);
    api.preview(draft.applicationId, controller.signal)
      .then(response => setPreview(response.body))
      .catch(error => { if (!isRequestCancelled(error)) setDiagnostics(authoringErrorLines(error)); });
    return () => controller.abort();
  }, [section, baseUrl, draft]);

  const visibleDiagnostics = draftLoad === "loading"
    ? diagnostics.filter(item => item.code !== "NETWORK_FAILURE")
    : diagnostics;

  if (!baseUrl) {
    return <section>
      <PageHeading title={section} description="DruChi Studio authors drafts through EAOS.Host. Browser storage is not the draft record." />
      <StatusBanner tone="warning" message={hostConfigurationMessage(hostConfig.problem ?? "missing")} />
    </section>;
  }

  const diagnosticsInDialog = section === "Applications" && (createOpen || applicationDialog);
  return <section className="workbench">
    <PageHeading
      title={section}
      description={description(section)}
      action={section === "Applications" ? <button className="primary" type="button" onClick={() => setCreateOpen(true)}><Plus size={16} aria-hidden="true" /> New Application</button> : undefined}
    />
    <DraftStatus section={section} load={draftLoad} />
    {activity && <StatusBanner message={activity} />}
    {notice && <StatusBanner tone="success" message={notice} onDismiss={() => setNotice("")} />}
    {!diagnosticsInDialog && visibleDiagnostics.length > 0 && <AuthoringDiagnostics items={visibleDiagnostics} />}
    {section === "Applications" && <Applications drafts={drafts} draft={draft} load={draftLoad} plugins={plugins} pluginLoad={pluginLoad} busy={busy} createOpen={createOpen} diagnostics={visibleDiagnostics} onSelect={selectDraft} onCreate={saveApplication} onUpdate={updateApplication} onDelete={deleteApplication} onCompose={saveComposition} onCloseCreate={() => { setCreateOpen(false); setDiagnostics([]); }} onDialogChange={setApplicationDialog} onDismissDialog={() => setDiagnostics([])} />}
    {section === "Plugins" && <Plugins plugins={plugins} pluginLoad={pluginLoad} busy={busy} onCreate={createPlugin} onUpdate={updatePlugin} onDelete={deletePlugin} onOpen={openPlugin} />}
    {section === "Models" && <ModelsWorkspace plugins={cataloguePlugins} pluginLoad={cataloguePluginLoad} busy={busy} diagnostics={visibleDiagnostics} onList={listCatalogueModels} onSave={saveCatalogueModel} onDelete={deleteCatalogueModel} />}
    {section === "Metadata" && <MetadataWorkspace onOpenModels={onOpenModels} />}
    {section === "Preview" && <Preview preview={preview} />}
  </section>;

  async function saveApplication(input: {
    applicationId: string;
    applicationCode: string;
    name: string;
    description: string;
    version: string;
    metadataNamespace: string;
  }) {
    let created = false;
    await run(async api => {
      const response = await api.create(input);
      created = true;
      setDraft(response.body);
      writeSelectedApplicationId(browserSession(), response.body.applicationId);
      setNotice(`Saved draft ${response.body.applicationId}, revision ${response.body.revision}.`);
    }, "Saving application draft...");
    return created;
  }

  async function updateApplication(input: ApplicationFormState) {
    if (!draft)
      return false;
    let saved = false;
    await run(async api => {
      const response = await api.update(draft.applicationId, input);
      saved = true;
      setDraft(response.body);
      writeSelectedApplicationId(browserSession(), response.body.applicationId);
      setNotice(`Saved draft ${response.body.name}, revision ${response.body.revision}.`);
    }, "Saving application draft...");
    return saved;
  }

  async function deleteApplication(applicationId: string, name: string) {
    let deleted = false;
    await run(async api => {
      await api.deleteApplication(applicationId);
      deleted = true;
      selectionCleared.current = true;
      clearSelectedApplicationId(browserSession());
      setDrafts(current => current.filter(item => item.applicationId !== applicationId));
      setDraft(null);
      setNotice(`Deleted application draft ${name}.`);
    }, "Deleting application draft...");
    return deleted;
  }

  async function createPlugin(input: UpsertPluginInput) {
    await run(async api => {
      const response = await api.createPlugin(input);
      setCatalogueStamp(value => value + 1);
      setNotice(`Saved catalogue plugin ${response.body.pluginId}.`);
    }, "Saving plugin...");
  }

  async function updatePlugin(input: UpsertPluginInput) {
    await run(async api => {
      const response = await api.updatePlugin(input.pluginId, input);
      setCatalogueStamp(value => value + 1);
      setNotice(`Saved catalogue plugin ${response.body.pluginId}, revision ${response.body.revision}.`);
    }, "Saving plugin...");
  }

  async function deletePlugin(pluginId: string) {
    let deleted = false;
    await run(async api => {
      await api.deletePlugin(pluginId);
      deleted = true;
      setCatalogueStamp(value => value + 1);
      setNotice(`Deleted catalogue plugin ${pluginId}.`);
    }, "Saving plugin...");
    return deleted;
  }

  async function openPlugin(pluginId: string) {
    try {
      const response = await createPlatformAuthoringApi(baseUrl).openPlugin(pluginId);
      return response.body;
    } catch (error) {
      if (!isRequestCancelled(error))
        setDiagnostics(authoringErrorLines(error));
      throw error;
    }
  }

  async function saveComposition(pluginId: string, requirement: string, versionRange: string, remove: boolean) {
    if (!draft)
      return false;
    let saved = false;
    const kept = draft.plugins.filter(item => item.pluginId !== pluginId);
    const items = remove ? kept : [...kept, { pluginId, requirement, versionRange }];
    await run(async api => {
      const response = await api.saveComposition(draft.applicationId, { items });
      saved = true;
      setDraft(response.body);
      setNotice(remove ? `Removed ${pluginId} from ${response.body.applicationId}. The catalogue record remains.` : `Composed ${pluginId} into ${response.body.applicationId}.`);
    }, "Saving application draft...");
    return saved;
  }

  function listCatalogueModels(pluginId: string) {
    return createCatalogueModelApi(baseUrl).listModels(pluginId).then(response => response.body.items);
  }

  async function saveCatalogueModel(pluginId: string, input: DefineEntityInput) {
    let saved = false;
    setBusy(true);
    setActivity("Saving entity...");
    setDiagnostics([]);
    setNotice("");
    try {
      await createCatalogueModelApi(baseUrl).saveModel(pluginId, input);
      saved = true;
      setNotice(`Saved entity ${input.entityId}.`);
    } catch (error) {
      if (!isRequestCancelled(error))
        setDiagnostics(authoringErrorLines(error));
    } finally {
      setBusy(false);
      setActivity("");
    }
    return saved;
  }

  async function deleteCatalogueModel(pluginId: string, entityId: string) {
    let deleted = false;
    setBusy(true);
    setActivity("Deleting entity...");
    setDiagnostics([]);
    setNotice("");
    try {
      await createCatalogueModelApi(baseUrl).deleteModel(pluginId, entityId);
      deleted = true;
      setNotice(`Deleted entity ${entityId}.`);
    } catch (error) {
      if (!isRequestCancelled(error))
        setDiagnostics(authoringErrorLines(error));
    } finally {
      setBusy(false);
      setActivity("");
    }
    return deleted;
  }

  function selectDraft(next: AuthoringDraft) {
    setDraft(next);
    writeSelectedApplicationId(browserSession(), next.applicationId);
  }

  async function run(action: (api: ReturnType<typeof createPlatformAuthoringApi>) => Promise<void>, activityLabel: string) {
    setBusy(true);
    setActivity(activityLabel);
    setDiagnostics([]);
    setNotice("");
    try {
      await action(createPlatformAuthoringApi(baseUrl));
    } catch (error) {
      if (!isRequestCancelled(error)) {
        if (import.meta.env.DEV)
          console.error("Authoring request failed.", error);
        setDiagnostics(authoringErrorLines(error));
      }
    } finally {
      setBusy(false);
      setActivity("");
    }
  }
}

function DraftStatus({ section, load }: {
  section: WorkbenchSection;
  load: DraftLoad;
}) {
  if (section === "Plugins" || section === "Models" || section === "Metadata")
    return null;
  if (load === "unavailable")
    return <StatusBanner tone="warning" message="EAOS.Host cannot be reached." />;
  if (section === "Applications" && load === "loading")
    return <StatusBanner message="Loading application draft..." />;
  if (load === "invalid")
    return <StatusBanner tone="warning" message="EAOS.Host returned an application draft response that could not be read." />;
  if (load === "failed")
    return <StatusBanner tone="warning" message="EAOS.Host could not load the application draft." />;
  return null;
}

function readDraftItems(body: { items?: AuthoringDraft[] } | undefined): AuthoringDraft[] | null {
  if (!body || !Array.isArray(body.items))
    return null;
  return body.items;
}

function browserSession(): Storage | undefined {
  try {
    return globalThis.sessionStorage;
  } catch {
    return undefined;
  }
}

interface ApplicationFormState {
  applicationId: string;
  applicationCode: string;
  name: string;
  description: string;
  version: string;
  metadataNamespace: string;
}

function emptyApplicationForm(): ApplicationFormState {
  return {
    applicationId: "",
    applicationCode: "",
    name: "",
    description: "",
    version: "1.0.0",
    metadataNamespace: ""
  };
}

function Applications({ drafts, draft, load, plugins, pluginLoad, busy, createOpen, diagnostics, onSelect, onCreate, onUpdate, onDelete, onCompose, onCloseCreate, onDialogChange, onDismissDialog }: {
  drafts: AuthoringDraft[];
  draft: AuthoringDraft | null;
  load: DraftLoad;
  plugins: CataloguePlugin[];
  pluginLoad: PluginLoad;
  busy: boolean;
  createOpen: boolean;
  diagnostics: Diagnostic[];
  onSelect: (draft: AuthoringDraft) => void;
  onCreate: (input: ApplicationFormState) => Promise<boolean>;
  onUpdate: (input: ApplicationFormState) => Promise<boolean>;
  onDelete: (applicationId: string, name: string) => Promise<boolean>;
  onCompose: (pluginId: string, requirement: string, versionRange: string, remove: boolean) => Promise<boolean>;
  onCloseCreate: () => void;
  onDialogChange: (open: boolean) => void;
  onDismissDialog: () => void;
}) {
  const [form, setForm] = useState<ApplicationFormState>(emptyApplicationForm);
  const [editForm, setEditForm] = useState<ApplicationFormState>(emptyApplicationForm);
  const [editOpen, setEditOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [removeTarget, setRemoveTarget] = useState<PendingPluginRemoval | null>(null);
  const removalInFlight = useRef(false);
  const [pluginId, setPluginId] = useState("");
  const [requirement, setRequirement] = useState("Mandatory");
  const [versionRange, setVersionRange] = useState("^1.0.0");

  useEffect(() => {
    onDialogChange(editOpen || deleteOpen || removeTarget !== null);
  }, [editOpen, deleteOpen, removeTarget, onDialogChange]);

  function closeCreate() {
    setForm(emptyApplicationForm());
    onCloseCreate();
  }

  function closeEdit() {
    setEditOpen(false);
    setEditForm(emptyApplicationForm());
    onDismissDialog();
  }

  function closeDelete() {
    setDeleteOpen(false);
    onDismissDialog();
  }

  function requestRemove(plugin: { pluginId: string; requirement: string; versionRange: string }) {
    if (!draft || busy || removalInFlight.current)
      return;
    setRemoveTarget({
      applicationId: draft.applicationId,
      pluginId: plugin.pluginId,
      requirement: plugin.requirement,
      versionRange: plugin.versionRange
    });
  }

  function closeRemove(force = false) {
    if (!force && removalInFlight.current)
      return;
    setRemoveTarget(null);
    onDismissDialog();
  }

  async function submitRemove() {
    if (removalInFlight.current || !draft || !removeTarget)
      return;
    if (draft.applicationId !== removeTarget.applicationId)
      return;
    removalInFlight.current = true;
    try {
      const removed = await onCompose(removeTarget.pluginId, removeTarget.requirement, removeTarget.versionRange, true);
      if (removed)
        closeRemove(true);
    } finally {
      removalInFlight.current = false;
    }
  }

  async function submitApplication(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const created = await onCreate(form);
    if (created)
      closeCreate();
  }

  async function submitEdit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const saved = await onUpdate(editForm);
    if (saved)
      closeEdit();
  }

  async function submitDelete() {
    if (!draft)
      return;
    const deleted = await onDelete(draft.applicationId, draft.name);
    if (deleted)
      closeDelete();
  }

  return <div className="workbench-grid">
    <div className="panel">
      <div className="panel-head"><div><h3>Saved drafts</h3><p>Open a draft from EAOS.Host</p></div></div>
      <div className="choice-list">
        {drafts.map(item => {
          const selected = item.applicationId === draft?.applicationId;
          return <button type="button" key={item.applicationId} className={selected ? "is-selected" : undefined} aria-current={selected ? "true" : undefined} onClick={() => onSelect(item)}>
            <strong>{item.name}</strong>
            <span>{item.applicationId}</span>
            {selected && <span className="selected-mark">Selected</span>}
          </button>;
        })}
        {load === "ready" && drafts.length === 0 && <p className="empty">No application draft is saved on EAOS.Host. Create one here.</p>}
      </div>
    </div>
    <PluginComposition draft={draft} plugins={plugins} pluginLoad={pluginLoad} busy={busy} pluginId={pluginId} requirement={requirement} versionRange={versionRange} onPluginId={setPluginId} onRequirement={setRequirement} onVersionRange={setVersionRange} onCompose={onCompose} onRemove={requestRemove} onEdit={() => { if (!draft) return; setEditForm(formFromDraft(draft)); setEditOpen(true); }} onDelete={() => setDeleteOpen(true)} />
    {createOpen && <NewApplicationDialog form={form} busy={busy} diagnostics={diagnostics} onChange={setForm} onSubmit={submitApplication} onClose={closeCreate} />}
    {editOpen && draft && <EditApplicationDialog form={editForm} busy={busy} diagnostics={diagnostics} onChange={setEditForm} onSubmit={submitEdit} onClose={closeEdit} />}
    {deleteOpen && draft && <DestructiveConfirmationDialog
      title="Delete Application"
      warning="You are about to permanently delete this application draft. This action cannot be undone."
      targetLabel="Application to delete"
      targetName={draft.name}
      instruction="Type the application name to confirm"
      expectedValue={draft.name}
      confirmLabel="Delete Application"
      placeholder="Enter application name"
      inputLabel="Confirm application name"
      closeLabel="Close delete application dialog"
      busy={busy}
      onConfirm={() => void submitDelete()}
      onCancel={closeDelete}
    >
      {diagnostics.length > 0 && <AuthoringDiagnostics items={diagnostics} />}
    </DestructiveConfirmationDialog>}
    {removeTarget && draft?.applicationId === removeTarget.applicationId && <DestructiveConfirmationDialog
      title="Remove Plugin"
      warning="This will remove the plugin from this application's composition."
      targetLabel="Plugin to remove"
      targetName={removeTarget.pluginId}
      instruction="Type the plugin ID to confirm"
      expectedValue={removeTarget.pluginId}
      confirmLabel="Remove Plugin"
      placeholder="Enter plugin ID"
      inputLabel="Confirm plugin ID"
      closeLabel="Close remove plugin dialog"
      busy={busy}
      onConfirm={() => void submitRemove()}
      onCancel={() => closeRemove()}
    >
      {diagnostics.length > 0 && <AuthoringDiagnostics items={diagnostics} />}
    </DestructiveConfirmationDialog>}
  </div>;
}

interface PendingPluginRemoval {
  applicationId: string;
  pluginId: string;
  requirement: string;
  versionRange: string;
}

function formFromDraft(draft: AuthoringDraft): ApplicationFormState {
  return {
    applicationId: draft.applicationId,
    applicationCode: draft.applicationCode,
    name: draft.name,
    description: draft.description,
    version: draft.version,
    metadataNamespace: draft.metadataNamespace
  };
}

function NewApplicationDialog({ form, busy, diagnostics, onChange, onSubmit, onClose }: {
  form: ApplicationFormState;
  busy: boolean;
  diagnostics: Diagnostic[];
  onChange: (form: ApplicationFormState) => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  onClose: () => void;
}) {
  const dialogRef = useDialogBehavior(onClose);
  return <div className="modal-backdrop">
    <div className="modal workbench-modal" role="dialog" aria-modal="true" aria-labelledby="new-application-title" aria-describedby="new-application-description" ref={dialogRef}>
      <div className="modal-head">
        <div>
          <h2 id="new-application-title">New Application</h2>
          <p id="new-application-description">Define a new application for EAOS.</p>
        </div>
        <button className="icon-btn" type="button" onClick={onClose} aria-label="Close new application dialog">Close</button>
      </div>
      <form onSubmit={onSubmit}>
        {diagnostics.length > 0 && <AuthoringDiagnostics items={diagnostics} />}
        <ApplicationFields form={form} onChange={onChange} />
        <div className="modal-actions">
          <Button variant="danger" type="button" onClick={onClose}>Cancel</Button>
          <button className="primary" type="submit" disabled={busy}>Create Application</button>
        </div>
      </form>
    </div>
  </div>;
}

function EditApplicationDialog({ form, busy, diagnostics, onChange, onSubmit, onClose }: {
  form: ApplicationFormState;
  busy: boolean;
  diagnostics: Diagnostic[];
  onChange: (form: ApplicationFormState) => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  onClose: () => void;
}) {
  const dialogRef = useDialogBehavior(onClose);
  return <div className="modal-backdrop">
    <div className="modal workbench-modal" role="dialog" aria-modal="true" aria-labelledby="edit-application-title" aria-describedby="edit-application-description" ref={dialogRef}>
      <div className="modal-head">
        <div>
          <h2 id="edit-application-title">Edit Application</h2>
          <p id="edit-application-description">Update the selected application definition.</p>
        </div>
        <button className="icon-btn" type="button" onClick={onClose} aria-label="Close edit application dialog">Close</button>
      </div>
      <form onSubmit={onSubmit}>
        {diagnostics.length > 0 && <AuthoringDiagnostics items={diagnostics} />}
        <ApplicationFields form={form} identityLocked onChange={onChange} />
        <div className="modal-actions">
          <Button variant="danger" type="button" onClick={onClose}>Cancel</Button>
          <Button variant="success" type="submit" disabled={busy}>Save Application</Button>
        </div>
      </form>
    </div>
  </div>;
}

function ApplicationFields({ form, identityLocked = false, onChange }: {
  form: ApplicationFormState;
  identityLocked?: boolean;
  onChange: (form: ApplicationFormState) => void;
}) {
  return <div className="form-grid">
    <Field label="Application id" value={form.applicationId} disabled={identityLocked} onChange={value => onChange({ ...form, applicationId: value })} />
    <Field label="Application code" value={form.applicationCode} onChange={value => onChange({ ...form, applicationCode: value })} />
    <Field label="Application name" value={form.name} onChange={value => onChange({ ...form, name: value })} />
    <Field label="Version" value={form.version} onChange={value => onChange({ ...form, version: value })} />
    <Field label="Metadata namespace" value={form.metadataNamespace} onChange={value => onChange({ ...form, metadataNamespace: value })} />
    <label className="full">Description<textarea aria-label="Description" value={form.description} onChange={event => onChange({ ...form, description: event.target.value })} /></label>
  </div>;
}

function PluginComposition({ draft, plugins, pluginLoad, busy, pluginId, requirement, versionRange, onPluginId, onRequirement, onVersionRange, onCompose, onRemove, onEdit, onDelete }: {
  draft: AuthoringDraft | null;
  plugins: CataloguePlugin[];
  pluginLoad: PluginLoad;
  busy: boolean;
  pluginId: string;
  requirement: string;
  versionRange: string;
  onPluginId: (value: string) => void;
  onRequirement: (value: string) => void;
  onVersionRange: (value: string) => void;
  onCompose: (pluginId: string, requirement: string, versionRange: string, remove: boolean) => Promise<boolean>;
  onRemove: (plugin: { pluginId: string; requirement: string; versionRange: string }) => void;
  onEdit: () => void;
  onDelete: () => void;
}) {
  return <section className="panel composition-panel">
    <div className="panel-head">
      <div>
        <h3>{draft ? <><span className="section-name">{draft.name}</span><span className="section-suffix"> - Plugin Composition</span></> : "Plugin Composition"}</h3>
        <p>{draft ? `${draft.name} uses catalogue plugins. Removing one does not delete the catalogue record.` : "Open a saved draft to compose catalogue plugins."}</p>
      </div>
      {draft && <div className="panel-actions">
        <button className="secondary" type="button" onClick={onEdit}>Edit Application</button>
        <button className="danger" type="button" onClick={onDelete}>Delete Application</button>
      </div>}
    </div>
    {!draft && <p className="empty">Open an application draft before composing plugins.</p>}
    {draft && <div className="composition-block">
      <h4>Selected Plugins</h4>
      {draft.plugins.length === 0 && <p className="empty">No catalogue plugin is composed into this application.</p>}
      {draft.plugins.map(plugin => <div className="plugin-row" key={plugin.pluginId}>
        <div className="plugin-meta">
          <strong className="plugin-id">{plugin.pluginId}</strong>
          {" "}
          <span className="plugin-requirement">{plugin.requirement}</span>
          <span className="plugin-separator" aria-hidden="true">{"  ·  "}</span>
          <span className="plugin-range">{plugin.versionRange}</span>
        </div>
        <button type="button" className="secondary" disabled={busy} onClick={() => onRemove(plugin)}>Remove {plugin.pluginId}</button>
      </div>)}
    </div>}
    {draft && <div className="composition-block">
      <h4>Add Plugin</h4>
      <p>Choose a catalogue plugin to add. These controls do not edit a plugin that is already selected.</p>
      {pluginLoad === "loading" && <p className="empty">Loading the plugin catalogue.</p>}
      {pluginLoad === "ready" && plugins.length === 0 && <p className="empty">No compatible registered plugin is available to add.</p>}
      {pluginLoad === "unavailable" && <p className="empty">EAOS.Host cannot be reached.</p>}
      {pluginLoad === "failed" && <p className="empty">Plugin composition catalogue could not be loaded.</p>}
      {plugins.length > 0 && <form className="form-grid" onSubmit={event => { event.preventDefault(); if (pluginId) void onCompose(pluginId, requirement, versionRange, false); }}>
        <label>Catalogue plugin<select aria-label="Catalogue plugin" value={pluginId} onChange={event => onPluginId(event.target.value)}><option value="">Select a plugin</option>{plugins.map(plugin => <option key={plugin.pluginId} value={plugin.pluginId}>{plugin.name} · {plugin.pluginId}</option>)}</select></label>
        <label>Composition requirement<select aria-label="Composition requirement" value={requirement} onChange={event => onRequirement(event.target.value)}><option>Mandatory</option><option>Optional</option></select></label>
        <Field label="Composition version range" value={versionRange} onChange={onVersionRange} />
        <div className="modal-actions"><button className="primary" type="submit" disabled={busy || !pluginId}>Add to composition</button></div>
      </form>}
    </div>}
  </section>;
}

function AuthoringDiagnostics({ items }: { items: Diagnostic[] }) {
  return <ul className="diagnostic-list" aria-label="Authoring diagnostics">
    {items.map(item => <li key={`${item.code}:${item.path}:${item.message}`}><code>{item.code}</code><span>{item.path}</span><p>{item.message}</p></li>)}
  </ul>;
}

function Plugins({ plugins, pluginLoad, busy, onCreate, onUpdate, onDelete, onOpen }: {
  plugins: CataloguePlugin[];
  pluginLoad: PluginLoad;
  busy: boolean;
  onCreate: (input: UpsertPluginInput) => Promise<void>;
  onUpdate: (input: UpsertPluginInput) => Promise<void>;
  onDelete: (pluginId: string) => Promise<boolean>;
  onOpen: (pluginId: string) => Promise<CataloguePlugin>;
}) {
  const [mode, setMode] = useState<"create" | "edit" | "details">("create");
  const [selected, setSelected] = useState<CataloguePlugin | null>(null);
  const [pendingDelete, setPendingDelete] = useState<CataloguePlugin | null>(null);
  const [form, setForm] = useState<PluginFormState>(emptyPluginForm());
  return <div className="workbench-grid">
    <div className="panel">
      <div className="panel-head"><div><h3>Plugin catalogue</h3><p>Independent of any application</p></div></div>
      {pluginLoad === "loading" && <p className="empty">Loading the plugin catalogue.</p>}
      {pluginLoad === "ready" && plugins.length === 0 && <p className="empty">No plugin has been saved in the catalogue.</p>}
      {pluginLoad === "unavailable" && <p className="empty">EAOS.Host cannot be reached.</p>}
      {pluginLoad === "failed" && <p className="empty">The plugin catalogue could not be loaded.</p>}
      <div className="choice-list">
        {plugins.map(plugin => <div key={plugin.pluginId}>
          <strong>{plugin.name}</strong>
          <span>{plugin.pluginId} · {plugin.publisherId} · {plugin.version} · {plugin.status}</span>
          <p>{plugin.description}</p>
          <p>Last modified {plugin.savedAtUtc}</p>
          <p>Category is not part of the accepted plugin manifest.</p>
          <button type="button" onClick={() => void onOpen(plugin.pluginId).then(opened => { setSelected(opened); setMode("details"); setPendingDelete(null); }).catch(() => undefined)}>View {plugin.pluginId}</button>
          <button type="button" onClick={() => beginEdit(plugin)}>Edit {plugin.pluginId}</button>
          <button type="button" onClick={() => { setPendingDelete(plugin); setSelected(plugin); }}>Delete {plugin.pluginId}</button>
        </div>)}
      </div>
    </div>
    <div>
      {pendingDelete && <div className="panel">
        <h3>Delete {pendingDelete.pluginId}</h3>
        <p>Delete this catalogue record only if no application composes it and no plugin depends on it.</p>
        <div className="modal-actions">
          <button className="primary" type="button" disabled={busy} onClick={() => void onDelete(pendingDelete.pluginId).then(deleted => { if (deleted) { setPendingDelete(null); setSelected(null); setMode("create"); } })}>Confirm delete</button>
          <button className="secondary" type="button" onClick={() => setPendingDelete(null)}>Cancel delete</button>
        </div>
      </div>}
      {mode === "details" && selected && <PluginDetails plugin={selected} />}
      {mode !== "details" && <form className="panel" onSubmit={event => { event.preventDefault(); void (mode === "edit" ? onUpdate(toInput(form)) : onCreate(toInput(form))); }}>
        <div className="panel-head"><div><h3>{mode === "edit" ? "Edit plugin" : "Create plugin"}</h3><p>The definition is stored in the catalogue. No application is required.</p></div></div>
        <div className="form-grid">
          <Field label="Plugin id" value={form.pluginId} disabled={mode === "edit"} onChange={value => setForm({ ...form, pluginId: value })} />
          <Field label="Plugin code" value={form.pluginCode} disabled={mode === "edit"} onChange={value => setForm({ ...form, pluginCode: value })} />
          <Field label="Plugin name" value={form.name} onChange={value => setForm({ ...form, name: value })} />
          <Field label="Publisher id" value={form.publisherId} disabled={mode === "edit"} onChange={value => setForm({ ...form, publisherId: value })} />
          <Field label="Plugin version" value={form.version} onChange={value => setForm({ ...form, version: value })} />
          <Field label="Contract compatibility" value={form.contractCompatibility} onChange={value => setForm({ ...form, contractCompatibility: value })} />
          <Field label="Schema compatibility" value={form.schemaCompatibility} onChange={value => setForm({ ...form, schemaCompatibility: value })} />
          <label className="full">Description<textarea aria-label="Description" value={form.description} onChange={event => setForm({ ...form, description: event.target.value })} /></label>
          {form.supportedApplications.map((item, index) => <div className="form-grid full" key={index}>
            <Field label={index === 0 ? "Supported application id" : `Supported application id ${index + 1}`} value={item.applicationId} onChange={value => updateSupport(index, { applicationId: value })} />
            <Field label={index === 0 ? "Supported application range" : `Supported application range ${index + 1}`} value={item.versionRange} onChange={value => updateSupport(index, { versionRange: value })} />
          </div>)}
          <label className="full">Dependencies<textarea aria-label="Dependencies" value={form.dependencies} onChange={event => setForm({ ...form, dependencies: event.target.value })} placeholder="plugin-id ^1.0.0" /></label>
          <label className="full">Declared capabilities<textarea aria-label="Declared capabilities" value={form.declaredCapabilities} onChange={event => setForm({ ...form, declaredCapabilities: event.target.value })} /></label>
          <label className="full">Required capabilities<textarea aria-label="Required capabilities" value={form.requiredCapabilities} onChange={event => setForm({ ...form, requiredCapabilities: event.target.value })} /></label>
          <label className="full">Database migrations<textarea aria-label="Database migrations" value={form.databaseRequirements} onChange={event => setForm({ ...form, databaseRequirements: event.target.value })} /></label>
        </div>
        <div className="modal-actions">
          <button className="secondary" type="button" onClick={() => setForm({ ...form, supportedApplications: [...form.supportedApplications, { applicationId: "", versionRange: "^1.0.0" }] })}>Add supported application</button>
          <Button variant="success" type="submit" disabled={busy}>{mode === "edit" ? "Save plugin changes" : "Save plugin"}</Button>
        </div>
      </form>}
    </div>
  </div>;

  function beginEdit(plugin: CataloguePlugin) {
    setSelected(plugin);
    setMode("edit");
    setPendingDelete(null);
    setForm(fromPlugin(plugin));
  }

  function updateSupport(index: number, patch: Partial<SupportedApplication>) {
    setForm({ ...form, supportedApplications: form.supportedApplications.map((item, itemIndex) => itemIndex === index ? { ...item, ...patch } : item) });
  }
}

function PluginDetails({ plugin }: { plugin: CataloguePlugin }) {
  return <div className="panel">
    <div className="panel-head"><div><h3>Plugin details</h3><p>{plugin.pluginId} can be opened without an application.</p></div></div>
    <dl className="detail-grid">
      <div><dt>Plugin id</dt><dd>{plugin.pluginId}</dd></div>
      <div><dt>Name</dt><dd>{plugin.name}</dd></div>
      <div><dt>Publisher</dt><dd>{plugin.publisherId}</dd></div>
      <div><dt>Version</dt><dd>{plugin.version}</dd></div>
      <div><dt>Status</dt><dd>{plugin.status}</dd></div>
      <div><dt>Last modified</dt><dd>{plugin.savedAtUtc}</dd></div>
      <div><dt>Description</dt><dd>{plugin.description}</dd></div>
      <div><dt>Contract compatibility</dt><dd>{plugin.contractCompatibility}</dd></div>
      <div><dt>Schema compatibility</dt><dd>{plugin.schemaCompatibility}</dd></div>
    </dl>
    <p>Category is not part of the accepted plugin manifest.</p>
    <h3>Supported applications</h3>
    <ul>{plugin.supportedApplications.map(item => <li key={item.applicationId}>{item.applicationId} · {item.versionRange}</li>)}</ul>
    <h3>Dependencies</h3>
    {plugin.dependencies.length === 0 && <p className="empty">No dependency is declared.</p>}
    <ul>{plugin.dependencies.map(item => <li key={item.pluginId}>{item.pluginId} · {item.versionRange}</li>)}</ul>
    <h3>Declared capabilities</h3>
    <p>{plugin.declaredCapabilities.join(", ") || "None"}</p>
    <h3>Required capabilities</h3>
    <p>{plugin.requiredCapabilities.join(", ") || "None"}</p>
    <h3>Database migrations</h3>
    <p>{plugin.databaseRequirements.join(", ") || "None"}</p>
  </div>;
}

function Preview({ preview }: { preview: AuthoringPreview | null }) {
  if (!preview)
    return <p className="empty">Open a saved draft to load its design-time preview.</p>;
  return <div className="panel">
    <StatusBanner tone="warning" message={preview.notice} />
    <div className="panel-head"><div><h3>{preview.label}</h3><p>{preview.definition.name} · {preview.definition.version} · revision {preview.definition.revision}</p></div><span className="preview-label">NOT RUNTIME</span></div>
    <p className="eyebrow">{preview.metadataExecution ? "Execution claimed" : "Metadata execution is off"}</p>
    {preview.definition.plugins.map(plugin => <p key={plugin.pluginId} className="scope-pill">{plugin.requirement} · {plugin.pluginId} · {plugin.versionRange}</p>)}
    <div className="preview-structure">
      {preview.definition.entities.map(entity => <article className="preview-entity" key={entity.entityId}>
        <h3>{entity.name?.trim() || entity.entityId}</h3>
        <p>{entity.entityId}{entity.description?.trim() ? ` · ${entity.description.trim()}` : ""}</p>
        <p>{entity.namespace}</p>
        <DataTable
          label={`${entity.entityId} fields`}
          data={entity.fields}
          getRowId={(field) => field.fieldId}
          enableGlobalFilter={false}
          showPagination={false}
          columns={[
            { id: "field", header: "Field", cell: ({ row }) => <code>{row.fieldId}</code> },
            { id: "label", header: "Label", accessor: (row) => row.displayLabel },
            { id: "type", header: "Type", accessor: (row) => row.dataType },
            { id: "required", header: "Required", accessor: (row) => row.required ? "Yes" : "No" },
            { id: "nullable", header: "Nullable", accessor: (row) => row.nullable ? "Yes" : "No" }
          ]}
        />
      </article>)}
    </div>
  </div>;
}

function Field({ label, value, onChange, disabled = false }: { label: string; value: string; onChange: (value: string) => void; disabled?: boolean }) {
  return <label>{label}<input aria-label={label} value={value} disabled={disabled} onChange={event => onChange(event.target.value)} /></label>;
}

function PageHeading({ title, description, action }: { title: string; description: string; action?: ReactNode }) {
  return <div className="page-heading"><div><div className="eyebrow">PLATFORM WORKBENCH</div><h1>{title}</h1><p>{description}</p></div>{action}</div>;
}

function emptyPluginForm(): PluginFormState {
  return {
    pluginId: "",
    pluginCode: "",
    name: "",
    description: "",
    publisherId: "druchi",
    version: "1.0.0",
    contractCompatibility: "^1.0.0",
    schemaCompatibility: "^1.0.0",
    supportedApplications: [{ applicationId: "", versionRange: "^1.0.0" }],
    dependencies: "",
    declaredCapabilities: "",
    requiredCapabilities: "",
    databaseRequirements: ""
  };
}

function fromPlugin(plugin: CataloguePlugin): PluginFormState {
  return {
    pluginId: plugin.pluginId,
    pluginCode: plugin.pluginCode,
    name: plugin.name,
    description: plugin.description,
    publisherId: plugin.publisherId,
    version: plugin.version,
    contractCompatibility: plugin.contractCompatibility,
    schemaCompatibility: plugin.schemaCompatibility,
    supportedApplications: plugin.supportedApplications,
    dependencies: plugin.dependencies.map(item => `${item.pluginId} ${item.versionRange}`).join("\n"),
    declaredCapabilities: plugin.declaredCapabilities.join("\n"),
    requiredCapabilities: plugin.requiredCapabilities.join("\n"),
    databaseRequirements: plugin.databaseRequirements.join("\n")
  };
}

function toInput(form: PluginFormState): UpsertPluginInput {
  return {
    pluginId: form.pluginId,
    pluginCode: form.pluginCode,
    name: form.name,
    description: form.description,
    publisherId: form.publisherId,
    version: form.version,
    contractCompatibility: form.contractCompatibility,
    schemaCompatibility: form.schemaCompatibility,
    supportedApplications: form.supportedApplications.filter(item => item.applicationId.trim()),
    dependencies: lines(form.dependencies).map(line => {
      const [pluginId, versionRange = ""] = line.split(/\s+/, 2);
      return { pluginId, versionRange };
    }),
    declaredCapabilities: lines(form.declaredCapabilities),
    requiredCapabilities: lines(form.requiredCapabilities),
    databaseRequirements: lines(form.databaseRequirements)
  };
}

function lines(value: string) {
  return value.split(/\r?\n/).map(item => item.trim()).filter(Boolean);
}

function description(section: WorkbenchSection) {
  switch (section) {
    case "Applications":
      return "Create an application product definition, reopen the saved draft, and compose catalogue plugins.";
    case "Plugins":
      return "Create, view, edit, and delete independent plugin definitions. No application selection is required.";
    case "Models":
      return "Author plugin-owned entities, entity metadata, fields, and field metadata. No application selection is required.";
    case "Metadata":
      return "Metadata authoring now lives in Models. This page remains so existing links keep working. Nothing here is executed.";
    case "Preview":
      return "Design-time structure loaded from the saved draft.";
  }
}
