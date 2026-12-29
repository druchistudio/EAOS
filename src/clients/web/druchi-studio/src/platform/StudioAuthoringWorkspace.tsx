import { useEffect, useRef, useState } from "react";
import {
  EntityFormService,
  InAppWorkspaceAdapter,
  InWindowPopupHost,
  MemoryWorkspaceStateStore,
  WorkspaceShell,
  detectPlatform,
  useWorkspaceSnapshot,
  type EntityFormPresentationMetadata,
  type WorkspaceFormRecord
} from "@eaos/entity-workspace";
import type { AuthoringEntity, CataloguePlugin, DefineEntityInput } from "./platformAuthoringApi";
import { EntityAuthoringForm, entityFormFromRecord, type AuthoringCommitResult } from "./EntityAuthoring";
import {
  STUDIO_AUTHORING_APPLICATION_ID,
  STUDIO_AUTHORING_ENTITY_ID,
  consumeStudioAuthoringOpen,
  publishStudioAuthoringSaved,
  subscribeStudioAuthoringOpens,
  type StudioAuthoringOpenRequest
} from "./studioAuthoringLaunch";

import { studioAuthoringPresentationForEntity } from "./studioAuthoringPresentation";
export function StudioAuthoringWorkspace({ plugins, busy, diagnostics, onList, onSave }: {
  plugins: CataloguePlugin[];
  busy: boolean;
  diagnostics: Array<{ code: string; path: string; message: string }>;
  onList: (pluginId: string) => Promise<AuthoringEntity[]>;
  onSave: (pluginId: string, input: DefineEntityInput) => Promise<boolean>;
}) {
  const submits = useRef(new Map<string, () => Promise<AuthoringCommitResult>>());
  const seen = useRef(new Set<string>());
  const onListRef = useRef(onList);
  const onSaveRef = useRef(onSave);
  onListRef.current = onList;
  onSaveRef.current = onSave;
  const [service] = useState(() => new EntityFormService({
    context: {
      tenantId: "druchi-studio",
      applicationId: STUDIO_AUTHORING_APPLICATION_ID,
      applicationInstanceId: "studio",
      userId: "studio-author",
      origin: window.location.origin
    },
    platform: detectPlatform(),
    adapter: new InAppWorkspaceAdapter(),
    store: new MemoryWorkspaceStateStore(),
    popupHost: new InWindowPopupHost(),
    applicationCode: "studio",
    metadataFor: studioAuthoringPresentationForEntity,
    authorize: async (request) => request.entityId === STUDIO_AUTHORING_ENTITY_ID
      ? { allowed: true }
      : { allowed: false, reason: "This workspace only opens Studio entity authoring." },
    workArea: { x: 0, y: 0, width: 1920, height: 1080 },
    saveForm: async (form) => {
      const submit = submits.current.get(form.formInstanceId);
      if (!submit) throw new Error("The authoring form is not mounted.");
      const result = await submit();
      if (!result.ok) throw new Error("Correct the entity validation before saving.");
      return { recordId: result.entityId };
    }
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);

  useEffect(() => subscribeStudioAuthoringOpens(request => {
    if (seen.current.has(request.requestId)) return;
    if (!request.pluginId.trim()) return;
    seen.current.add(request.requestId);
    consumeStudioAuthoringOpen(request.requestId);
    void service.open({
      applicationId: STUDIO_AUTHORING_APPLICATION_ID,
      entityId: STUDIO_AUTHORING_ENTITY_ID,
      operation: request.operation,
      recordId: request.operation === "edit" ? `${request.pluginId}:${request.authoredEntityId ?? ""}` : undefined,
      parentContext: request.pluginId,
      reuseKey: request.operation === "create" ? request.draftKey : undefined,
      title: request.operation === "create" ? "New Entity" : `Edit ${request.authoredEntityId ?? "entity"}`,
      initialValues: {
        pluginId: request.pluginId,
        authoredEntityId: request.authoredEntityId ?? "",
        draftKey: request.draftKey
      }
    }).catch(() => undefined);
  }), [service]);

  return (
    <WorkspaceShell
      snapshot={snapshot}
      onActivate={(id) => service.manager.focus(id)}
      onCloseForm={(id) => void service.close(id)}
      onCloseWorkspace={() => service.manager.closeWorkspace()}
      onSave={(id) => void service.save(id).catch(() => undefined)}
      onSaveAndClose={(id) => void service.manager.saveAndClose(id).catch(() => undefined)}
      onAddAnother={(id) => void service.manager.addAnother(id).catch(() => undefined)}
      onCancel={() => service.manager.cancelGuard()}
      onDiscard={() => void service.manager.confirmGuard("discard")}
      onConfirmSave={() => void service.manager.confirmGuard("save")}
      renderForm={(form) => (
        <AuthoringFormSlot
          form={form}
          plugins={plugins}
          busy={busy}
          diagnostics={diagnostics}
          onList={onListRef.current}
          onSave={onSaveRef.current}
          onDirty={() => service.manager.markDirty(form.formInstanceId, true)}
          onDisplayName={(name) => service.manager.setDisplayName(form.formInstanceId, name)}
          onClose={() => void service.close(form.formInstanceId)}
          onWorkspaceSave={() => void service.save(form.formInstanceId).catch(() => undefined)}
          onBindSubmit={(submit) => { submits.current.set(form.formInstanceId, submit); }}
        />
      )}
    />
  );
}

function AuthoringFormSlot({ form, plugins, busy, diagnostics, onList, onSave, onDirty, onDisplayName, onClose, onBindSubmit, onWorkspaceSave }: {
  form: WorkspaceFormRecord;
  plugins: CataloguePlugin[];
  busy: boolean;
  diagnostics: Array<{ code: string; path: string; message: string }>;
  onList: (pluginId: string) => Promise<AuthoringEntity[]>;
  onSave: (pluginId: string, input: DefineEntityInput) => Promise<boolean>;
  onDirty: () => void;
  onDisplayName: (name: string) => void;
  onClose: () => void;
  onBindSubmit: (submit: () => Promise<AuthoringCommitResult>) => void;
  onWorkspaceSave: () => void;
}) {
  const pluginId = String(form.values.pluginId ?? "");
  const authoredEntityId = String(form.values.authoredEntityId ?? "");
  const plugin = plugins.find(item => item.pluginId === pluginId) ?? null;
  const [existing, setExisting] = useState<AuthoringEntity[]>([]);
  const [record, setRecord] = useState<AuthoringEntity | null>(null);
  const [loaded, setLoaded] = useState(false);

  useEffect(() => {
    if (!pluginId) return;
    let cancelled = false;
    onList(pluginId)
      .then(items => {
        if (cancelled) return;
        setExisting(items);
        setRecord(items.find(item => item.entityId === authoredEntityId) ?? null);
        setLoaded(true);
      })
      .catch(() => {
        if (!cancelled) setLoaded(true);
      });
    return () => { cancelled = true; };
  }, [pluginId, authoredEntityId, onList]);

  if (!plugin) return <p role="alert">The owning plugin is not available for this authoring form.</p>;
  if (form.operation !== "create" && !loaded) return <p>Loading {authoredEntityId}.</p>;
  if (form.operation !== "create" && !record) return <p role="alert">The selected entity could not be loaded.</p>;

  return (
    <EntityAuthoringForm
      mode={form.operation === "create" ? "create" : "edit"}
      plugin={plugin}
      initial={record ? entityFormFromRecord(record) : null}
      existing={existing}
      busy={busy}
      diagnostics={diagnostics}
      onDirty={onDirty}
      onDisplayName={onDisplayName}
      onClose={onClose}
      onBindSubmit={onBindSubmit}
      onWorkspaceSave={onWorkspaceSave}
      onSave={async input => {
        const saved = await onSave(plugin.pluginId, input);
        if (!saved) return false;
        publishStudioAuthoringSaved({ pluginId: plugin.pluginId, entityId: input.entityId });
        const items = await onList(plugin.pluginId).catch(() => existing);
        setExisting(items);
        return true;
      }}
    />
  );
}

export type { StudioAuthoringOpenRequest };
