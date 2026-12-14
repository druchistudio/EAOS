import type { WorkspaceContainerAdapter } from "../adapters/adapters";
import type { EntityFormOperation } from "../presentation/model";
import type { ResolvedEntityPresentation } from "../presentation/resolve";
import { formReuseIdentity, type PersistedWorkspaceState, type TrustedWorkspaceContext, type WorkspaceStateStore } from "./identity";
import { WorkspaceLifecycleManager, type CloseGuard } from "./lifecycle";
import type { WorkspaceCommunicationService } from "./messages";
import type { WorkspaceFormRecord } from "./lifecycle";

export interface WorkspaceSnapshot {
  workspaceId: string;
  forms: readonly WorkspaceFormRecord[];
  activeFormId: string | null;
  guard: null | { kind: "form" | "workspace"; formInstanceId?: string; dirtyIds: string[] };
  container: "unopened" | "web" | "desktop" | "mobile" | "in-app-fallback";
  nativeWindowCount: number;
  targetName: string | null;
}

export interface OpenFormInput {
  entityId: string;
  operation: EntityFormOperation;
  recordId?: string;
  parentContext?: string;
  reuseKey?: string;
  title?: string;
  initialValues?: Record<string, unknown>;
  presentation: ResolvedEntityPresentation;
}

export interface EntityWorkspaceManagerOptions {
  context: TrustedWorkspaceContext;
  workspaceId: string;
  adapter: WorkspaceContainerAdapter;
  store: WorkspaceStateStore;
  communication: WorkspaceCommunicationService;
  createId: () => string;
  targetName: string;
  url: string;
  saveForm?: (form: WorkspaceFormRecord) => Promise<{ recordId: string }>;
  closeWorkspaceWhenLastFormCloses?: boolean;
}

export class EntityWorkspaceManager {
  private readonly forms: WorkspaceFormRecord[] = [];
  private activeFormId: string | null = null;
  private guard: WorkspaceSnapshot["guard"] = null;
  private container: WorkspaceSnapshot["container"] = "unopened";
  private targetName: string | null = null;
  private readonly lifecycle = new WorkspaceLifecycleManager();
  private readonly listeners = new Set<() => void>();
  private snapshot: WorkspaceSnapshot;
  private readonly remembered = new Map<string, { maximized: boolean; x: number; y: number; width: number; height: number }>();

  constructor(private readonly options: EntityWorkspaceManagerOptions) {
    this.snapshot = this.build();
  }

  subscribe = (listener: () => void): (() => void) => {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  };

  getSnapshot = (): WorkspaceSnapshot => this.snapshot;

  async open(input: OpenFormInput): Promise<{ formInstanceId: string; reusedForm: boolean; reusedContainer: boolean; container: WorkspaceSnapshot["container"] }> {
    const draftId = this.options.createId();
    const identityKey = formReuseIdentity(input, draftId);
    const existing = this.forms.find((form) => form.identityKey === identityKey);
    if (existing) {
      this.activeFormId = existing.formInstanceId;
      await this.ensureContainer(input.presentation);
      this.emit();
      this.persist();
      return { formInstanceId: existing.formInstanceId, reusedForm: true, reusedContainer: true, container: this.container };
    }
    const form: WorkspaceFormRecord = {
      formInstanceId: this.options.createId(),
      identityKey,
      entityId: input.entityId,
      operation: input.operation,
      recordId: input.recordId,
      parentContext: input.parentContext,
      title: input.title ?? `${input.entityId} ${input.operation}`,
      dirty: false,
      saving: false,
      values: { ...(input.initialValues ?? {}) },
      presentation: input.presentation
    };
    this.forms.push(form);
    this.activeFormId = form.formInstanceId;
    if (this.options.adapter.platform === "mobile" && "push" in this.options.adapter) {
      (this.options.adapter as { push(id: string): void }).push(form.formInstanceId);
    }
    const opened = await this.ensureContainer(input.presentation);
    this.emit();
    this.persist();
    this.options.communication.publish("workspace.state.changed", { activeFormId: form.formInstanceId }, form.formInstanceId);
    return { formInstanceId: form.formInstanceId, reusedForm: false, reusedContainer: opened.reused, container: this.container };
  }

  focus(formInstanceId: string): void {
    if (!this.forms.some((form) => form.formInstanceId === formInstanceId)) return;
    this.activeFormId = formInstanceId;
    const form = this.forms.find((item) => item.formInstanceId === formInstanceId);
    if (form && this.targetName) void this.options.adapter.applyWindow(this.targetName, form.presentation);
    this.emit();
  }

  markDirty(formInstanceId: string, dirty: boolean, values?: Record<string, unknown>): void {
    const form = this.require(formInstanceId);
    form.dirty = dirty;
    if (values) form.values = { ...values };
    this.options.communication.publish("form.dirty.changed", { dirty }, formInstanceId);
    this.emit();
    this.persist();
  }

  async save(formInstanceId: string): Promise<void> {
    const form = this.require(formInstanceId);
    if (form.saving) throw new Error("Save is already in progress.");
    if (!this.options.saveForm) {
      form.error = "save_handler_missing";
      this.emit();
      throw new Error("No save handler is registered for this workspace.");
    }
    form.saving = true;
    form.error = undefined;
    this.options.communication.publish("form.save.started", {}, formInstanceId);
    this.emit();
    try {
      const result = await this.options.saveForm(form);
      form.saving = false;
      form.dirty = false;
      form.recordId = result.recordId;
      form.error = undefined;
      this.options.communication.publish("record.saved", { entityId: form.entityId, recordId: result.recordId, operation: form.operation }, formInstanceId);
      this.emit();
      this.persist();
    } catch (error) {
      form.saving = false;
      form.dirty = true;
      form.error = error instanceof Error ? error.message : "save_failed";
      this.emit();
      this.persist();
      throw error;
    }
  }

  async close(formInstanceId: string): Promise<CloseGuard> {
    const decision = this.requestCloseForm(formInstanceId);
    if (decision.status === "allowed") {
      this.remove(formInstanceId);
      this.guard = null;
      this.emit();
      this.persist();
    }
    return decision;
  }

  async saveAndClose(formInstanceId: string): Promise<void> {
    await this.save(formInstanceId);
    this.remove(formInstanceId);
    this.guard = null;
    this.emit();
    this.persist();
  }

  async addAnother(formInstanceId: string): Promise<string> {
    const form = this.require(formInstanceId);
    if (form.operation !== "create") throw new Error("Save and New is only available for create forms.");
    await this.save(formInstanceId);
    const pluginId = form.parentContext ?? (typeof form.values.pluginId === "string" ? form.values.pluginId : "");
    const opened = await this.open({
      entityId: form.entityId,
      operation: "create",
      parentContext: form.parentContext,
      reuseKey: this.options.createId(),
      title: form.title,
      initialValues: pluginId ? { pluginId } : {},
      presentation: form.presentation
    });
    this.remove(formInstanceId);
    this.activeFormId = opened.formInstanceId;
    this.guard = null;
    this.emit();
    this.persist();
    return opened.formInstanceId;
  }

  requestCloseForm(formInstanceId: string): CloseGuard {
    const decision = this.lifecycle.requestCloseForm(this.forms.find((form) => form.formInstanceId === formInstanceId));
    this.guard = decision.status === "confirm" ? { kind: "form", formInstanceId, dirtyIds: decision.dirtyIds } : null;
    this.emit();
    return decision;
  }

  requestCloseWorkspace(): CloseGuard {
    const decision = this.lifecycle.requestCloseWorkspace(this.forms);
    this.guard = decision.status === "confirm" ? { kind: "workspace", dirtyIds: decision.dirtyIds } : null;
    this.emit();
    return decision;
  }

  /** Uses the workspace close guard. A clean workspace closes immediately. */
  closeWorkspace(): CloseGuard {
    const decision = this.requestCloseWorkspace();
    if (decision.status === "allowed") void this.finishCloseWorkspace();
    return decision;
  }

  setDisplayName(formInstanceId: string, name: string): void {
    const form = this.forms.find((item) => item.formInstanceId === formInstanceId);
    if (!form) return;
    if (form.operation !== "create" && (form.displayName ?? "").length > 0) return;
    const next = name.trim();
    if (form.displayName === next) return;
    form.displayName = next;
    this.emit();
  }

  cancelGuard(): void {
    this.guard = null;
    this.emit();
  }

  async confirmGuard(decision: "save" | "discard"): Promise<void> {
    const guard = this.guard;
    if (!guard) return;
    if (decision === "save") {
      for (const id of guard.dirtyIds) await this.save(id);
    }
    if (guard.kind === "form" && guard.formInstanceId) this.remove(guard.formInstanceId);
    if (guard.kind === "workspace") {
      await this.finishCloseWorkspace();
      return;
    }
    this.guard = null;
    this.emit();
    this.persist();
  }

  async handleSystemBack(): Promise<"closed-form" | "confirm" | "blocked" | "idle"> {
    if (!this.activeFormId) return "idle";
    const decision = this.requestCloseForm(this.activeFormId);
    if (decision.status === "blocked") return "blocked";
    if (decision.status === "confirm") return "confirm";
    this.remove(this.activeFormId);
    this.emit();
    return "closed-form";
  }

  async restore(authorize: (form: { entityId: string; operation: EntityFormOperation; recordId?: string }) => Promise<boolean>): Promise<{ restored: string[]; rejected: string[] }> {
    const saved = this.options.store.load();
    const restored: string[] = [];
    const rejected: string[] = [];
    if (!saved || saved.workspaceId !== this.options.workspaceId || saved.tenantId !== this.options.context.tenantId) return { restored, rejected };
    for (const form of saved.forms) {
      const allowed = await authorize({ entityId: form.entityId, operation: form.operation, recordId: form.recordId });
      if (!allowed) {
        rejected.push(form.formInstanceId);
        continue;
      }
      restored.push(form.formInstanceId);
      this.forms.push({
        formInstanceId: form.formInstanceId,
        identityKey: formReuseIdentity(form, form.formInstanceId),
        entityId: form.entityId,
        operation: form.operation,
        recordId: form.recordId,
        parentContext: form.parentContext,
        title: form.title,
        dirty: form.dirty,
        saving: false,
        values: form.values,
        presentation: emptyPresentation()
      });
    }
    this.activeFormId = saved.activeFormId && restored.includes(saved.activeFormId) ? saved.activeFormId : restored[0] ?? null;
    this.emit();
    return { restored, rejected };
  }

  private async ensureContainer(presentation: ResolvedEntityPresentation): Promise<{ reused: boolean }> {
    const result = await this.options.adapter.open({
      targetName: this.options.targetName,
      url: this.options.url,
      window: presentation
    });
    this.targetName = this.options.targetName;
    if (!result.available) this.container = "in-app-fallback";
    else this.container = this.options.adapter.platform;
    if (presentation.rememberState && presentation.windowSizingApplied) {
      this.remembered.set(this.rememberKey(presentation), {
        maximized: presentation.maximized,
        x: presentation.x,
        y: presentation.y,
        width: presentation.width,
        height: presentation.height
      });
    }
    if (this.targetName) await this.options.adapter.applyWindow(this.targetName, presentation);
    return { reused: result.reused || this.forms.length > 1 };
  }

  private async finishCloseWorkspace(): Promise<void> {
    const ids = this.forms.map((form) => form.formInstanceId);
    for (const id of ids) this.remove(id);
    if (this.targetName) await this.options.adapter.close(this.targetName);
    this.container = "unopened";
    this.guard = null;
    this.emit();
    this.persist();
  }

  private remove(formInstanceId: string): void {
    const index = this.forms.findIndex((form) => form.formInstanceId === formInstanceId);
    if (index < 0) return;
    this.forms.splice(index, 1);
    this.options.communication.publish("form.closed", {}, formInstanceId);
    if (this.options.adapter.platform === "mobile" && "pop" in this.options.adapter) {
      (this.options.adapter as { pop(): string | undefined }).pop();
    }
    if (this.activeFormId === formInstanceId) this.activeFormId = this.forms[0]?.formInstanceId ?? null;
    if (this.forms.length === 0 && this.options.closeWorkspaceWhenLastFormCloses && this.targetName) {
      void this.options.adapter.close(this.targetName);
      this.container = "unopened";
    }
  }

  private require(formInstanceId: string): WorkspaceFormRecord {
    const form = this.forms.find((item) => item.formInstanceId === formInstanceId);
    if (!form) throw new Error("Form instance was not found.");
    return form;
  }

  private persist(): void {
    const state: PersistedWorkspaceState = {
      schemaVersion: 1,
      workspaceId: this.options.workspaceId,
      tenantId: this.options.context.tenantId,
      applicationId: this.options.context.applicationId,
      applicationInstanceId: this.options.context.applicationInstanceId,
      activeFormId: this.activeFormId,
      forms: this.forms.map((form) => ({
        formInstanceId: form.formInstanceId,
        entityId: form.entityId,
        operation: form.operation,
        recordId: form.recordId,
        parentContext: form.parentContext,
        title: form.title,
        values: form.values,
        dirty: form.dirty
      })),
      remembered: Object.fromEntries(this.remembered)
    };
    this.options.store.save(state);
  }

  private rememberKey(presentation: ResolvedEntityPresentation): string {
    return `${presentation.mode}:${presentation.sizeProfile}:${presentation.requestedState}`;
  }

  private emit(): void {
    this.snapshot = this.build();
    for (const listener of this.listeners) listener();
  }

  private build(): WorkspaceSnapshot {
    return {
      workspaceId: this.options.workspaceId,
      forms: this.forms.map((form) => ({ ...form, values: { ...form.values } })),
      activeFormId: this.activeFormId,
      guard: this.guard,
      container: this.container,
      nativeWindowCount: this.options.adapter.nativeWindowCount,
      targetName: this.targetName
    };
  }
}

function emptyPresentation(): ResolvedEntityPresentation {
  return {
    mode: "workspace",
    modeSource: "builtin",
    target: "current-window",
    targetSource: "builtin",
    sidebar: "hidden",
    sidebarSource: "builtin",
    sidebarInherited: false,
    applicationHeader: "compact",
    informationBar: "hidden",
    informationBarSource: "builtin",
    informationBarExplicitlyHidden: false,
    breadcrumb: "visible",
    workspaceTabs: "visible",
    windowSizingApplied: false,
    attemptsBrowserResize: false,
    layout: "constrained",
    requestedState: "auto",
    sizeProfile: "standard",
    maximized: false,
    width: 0,
    height: 0,
    contentWidth: 0,
    contentHeight: 0,
    minWidth: 0,
    minHeight: 0,
    maxWidth: null,
    maxHeight: null,
    resizable: false,
    rememberState: false,
    rememberedStateRestored: false,
    mobilePresentation: "full-screen",
    mobileInformationBar: "collapsible",
    mobileActions: "sticky-bottom",
    metadataGrantsPermission: false,
    windowStateSource: "builtin",
    x: 0,
    y: 0
  };
}
