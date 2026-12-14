import { useEffect, useMemo, useRef, useState } from "react";
import { Button } from "@eaos/ui";
import {
  EntityFormService,
  InAppWorkspaceAdapter,
  MemoryWorkspaceStateStore,
  WorkspaceShell,
  formPresentationForEntity,
  resolvePresentation,
  useWorkspaceSnapshot,
  type EntityFormHandle,
  type PopupHost
} from "@eaos/entity-workspace";
import { FormViewEngine, type FormServices } from "../../../application/src/engines/FormView.tsx";
import type { DetailRow, RuntimeEntity, RuntimeRecord } from "../../../application/src/engines/types.ts";

export interface ManagementFormRequest {
  operation: "create" | "edit" | "view";
  record: RuntimeRecord | null;
}

class ObservingPopupHost implements PopupHost {
  readonly opened: { formInstanceId: string; entityId: string; operation: ManagementFormRequest["operation"]; recordId?: string }[] = [];

  constructor(private readonly notify: () => void) {}

  open(request: { formInstanceId: string; entityId: string; operation: ManagementFormRequest["operation"]; recordId?: string }): void {
    this.opened.push(request);
    this.notify();
  }

  close(formInstanceId: string): void {
    const index = this.opened.findIndex((item) => item.formInstanceId === formInstanceId);
    if (index >= 0) this.opened.splice(index, 1);
    this.notify();
  }
}

export function ManagementEntityForm({
  entity,
  request,
  onClose,
  onCommit
}: {
  entity: RuntimeEntity;
  request: ManagementFormRequest | null;
  onClose: () => void;
  onCommit: (operation: "create" | "edit", row: DetailRow) => Promise<void>;
}) {
  const [, refresh] = useState(0);
  const popupHost = useRef(new ObservingPopupHost(() => refresh((value) => value + 1)));
  const submitRef = useRef<(() => Promise<{ recordId: string }>) | null>(null);
  const requestRef = useRef(request);
  requestRef.current = request;
  const [service] = useState(() => new EntityFormService({
    context: {
      tenantId: "smp",
      applicationId: "eaos-smp",
      applicationInstanceId: "management",
      userId: "smp-administrator",
      origin: window.location.origin
    },
    platform: "web",
    adapter: new InAppWorkspaceAdapter(),
    store: new MemoryWorkspaceStateStore(),
    popupHost: popupHost.current,
    applicationCode: "smp",
    metadataFor: formPresentationForEntity,
    authorize: async (candidate) => {
      if (candidate.entityId !== entity.id) return { allowed: false, reason: "This form belongs to another entity." };
      if (candidate.operation === "create" && !entity.list.allowCreate) return { allowed: false, reason: "Create is not allowed." };
      if (candidate.operation === "edit" && !entity.list.allowEdit) return { allowed: false, reason: "Edit is not allowed." };
      if (candidate.operation === "view" && !entity.list.allowView) return { allowed: false, reason: "View is not allowed." };
      return { allowed: true };
    },
    saveForm: async () => {
      if (!submitRef.current) throw new Error("The form is not ready to save.");
      return submitRef.current();
    }
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);
  const [handle, setHandle] = useState<EntityFormHandle | null>(null);
  const [error, setError] = useState<string | null>(null);
  const presentation = request
    ? resolvePresentation({ operation: request.operation, platform: "web", entity: formPresentationForEntity(entity.id) })
    : null;

  useEffect(() => {
    if (!request) {
      setHandle(null);
      return;
    }
    let cancelled = false;
    setError(null);
    void service.open({
      applicationId: "eaos-smp",
      entityId: entity.id,
      operation: request.operation,
      recordId: request.record?.id,
      title: entity.name
    }).then((opened) => {
      if (cancelled) {
        void service.close(opened.formInstanceId);
        return;
      }
      setHandle(opened);
    }).catch((reason: unknown) => {
      if (!cancelled) setError(reason instanceof Error ? reason.message : "The form could not be opened.");
    });
    return () => { cancelled = true; };
  }, [entity, request, service]);

  const services = useMemo<FormServices>(() => ({
    lookups: {},
    ensureLookup: () => undefined,
    query: async () => [],
    save: async (_target, body) => {
      const current = requestRef.current;
      if (!current || current.operation === "view") throw new Error("View does not save this record.");
      const row: DetailRow = {
        id: current.record?.id ?? body.values.id ?? "",
        version: body.version,
        values: body.values,
        details: body.details
      };
      await onCommit(current.operation, row);
      return { id: row.id || body.values.id || "", version: body.version + 1, values: body.values, details: {} };
    },
    command: async () => { throw new Error("This management record has no extra form command."); }
  }), [onCommit]);

  async function closeActive() {
    if (handle) await service.close(handle.formInstanceId);
    setHandle(null);
    onClose();
  }

  if (!request) return null;

  const record = request.operation === "create" ? null : request.record;
  const form = (host: "workspace" | "popup") => (
    <FormViewEngine
      entity={entity}
      entities={[entity]}
      mode={request.operation}
      record={record}
      services={services}
      host={host}
      serverError={error}
      onDirty={(dirty) => { if (handle && handle.container !== "popup") service.manager.markDirty(handle.formInstanceId, dirty); }}
      onBind={(submit) => { submitRef.current = submit; }}
      onCancel={() => { void closeActive(); }}
    />
  );

  if (presentation?.mode === "workspace" || handle?.container === "workspace" || handle?.container === "in-app-fallback") {
    return (
      <WorkspaceShell
        snapshot={snapshot}
        onActivate={(id) => service.manager.focus(id)}
        onCloseForm={(id) => void service.close(id).then(() => onClose())}
        onCloseWorkspace={() => { void closeActive(); }}
        onSave={(id) => void service.save(id)}
        onSaveAndClose={(id) => void service.manager.saveAndClose(id).then(() => onClose())}
        onAddAnother={(id) => void service.manager.addAnother(id)}
        onCancel={() => service.manager.cancelGuard()}
        onDiscard={() => void service.manager.confirmGuard("discard")}
        onConfirmSave={() => void service.manager.confirmGuard("save")}
        renderForm={() => form("workspace")}
      />
    );
  }

  return (
    <div className="runtime-popup" role="dialog" aria-label={entity.name} data-presentation="popup" data-form-host="entity-workspace">
      {error ? <p className="notice error" role="alert">{error}</p> : null}
      {form("workspace")}
      <div className="actions">
        {request.operation !== "view" ? <Button type="button" onClick={() => void submitRef.current?.().then(() => closeActive()).catch(() => undefined)}>Save</Button> : null}
        <Button type="button" variant="outline" onClick={() => void closeActive()}>Cancel</Button>
      </div>
    </div>
  );
}
