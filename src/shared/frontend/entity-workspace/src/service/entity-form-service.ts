import type { WorkspaceContainerAdapter } from "../adapters/adapters";
import { resolvePresentation, type ResolvedEntityPresentation } from "../presentation/resolve";
import type { EntityFormOperation, EntityFormPresentationMetadata, FormComplexityHint, OperationFormPresentation, PresentationPlatform } from "../presentation/model";
import { assertWorkspaceUrlSafe, readAuthorityFromUrl, workspaceIdFor, workspaceRoute, workspaceTargetName, type TrustedWorkspaceContext, type WorkspaceStateStore } from "../workspace/identity";
import { EntityWorkspaceManager, type OpenFormInput } from "../workspace/manager";
import type { CloseGuard } from "../workspace/lifecycle";
import { WorkspaceCommunicationService } from "../workspace/messages";
import type { DisplayWorkArea } from "../presentation/model";

export class EntityFormError extends Error {
  readonly code: string;

  constructor(code: string, message: string) {
    super(message);
    this.name = "EntityFormError";
    this.code = code;
  }
}

export interface EntityFormOpenRequest {
  applicationId: string;
  entityId: string;
  operation: EntityFormOperation;
  recordId?: string;
  parentContext?: string;
  initialValues?: Record<string, unknown>;
  reuseKey?: string;
  title?: string;
}

export interface EntityFormHandle {
  formInstanceId: string;
  workspaceId: string;
  container: "popup" | "workspace" | "in-app-fallback";
  reusedForm: boolean;
}

export interface PopupHost {
  open(request: { formInstanceId: string; entityId: string; operation: EntityFormOperation; recordId?: string }): void;
  close(formInstanceId: string): void;
}

export interface EntityFormServiceOptions {
  context: TrustedWorkspaceContext;
  platform: PresentationPlatform;
  adapter: WorkspaceContainerAdapter;
  store: WorkspaceStateStore;
  popupHost: PopupHost;
  metadataFor: (entityId: string) => EntityFormPresentationMetadata | null;
  authorize: (request: { entityId: string; operation: EntityFormOperation; recordId?: string }) => Promise<{ allowed: boolean; reason?: string }>;
  applicationDefaults?: OperationFormPresentation | null;
  complexityFor?: (entityId: string, operation: EntityFormOperation) => FormComplexityHint;
  workArea?: DisplayWorkArea;
  rememberedFor?: (entityId: string, operation: EntityFormOperation) => { maximized: boolean; x: number; y: number; width: number; height: number } | null;
  createId?: () => string;
  saveForm?: EntityWorkspaceManager extends never ? never : ConstructorSave;
  applicationCode: string;
}

type ConstructorSave = NonNullable<ConstructorParameters<typeof EntityWorkspaceManager>[0]["saveForm"]>;

export class EntityFormService {
  readonly workspaceId: string;
  readonly manager: EntityWorkspaceManager;
  readonly communication: WorkspaceCommunicationService;
  private readonly popups = new Set<string>();
  private sequence = 0;

  constructor(private readonly options: EntityFormServiceOptions) {
    this.workspaceId = workspaceIdFor(options.context);
    const createId = options.createId ?? (() => `form-${++this.sequence}`);
    this.communication = new WorkspaceCommunicationService({
      workspaceId: this.workspaceId,
      origin: options.context.origin,
      post: () => undefined,
      createId
    });
    const url = workspaceRoute(options.applicationCode, options.context.applicationInstanceId);
    assertWorkspaceUrlSafe(url);
    this.manager = new EntityWorkspaceManager({
      context: options.context,
      workspaceId: this.workspaceId,
      adapter: options.adapter,
      store: options.store,
      communication: this.communication,
      createId,
      targetName: workspaceTargetName(options.context.applicationId),
      url,
      saveForm: options.saveForm
    });
  }

  async open(request: EntityFormOpenRequest): Promise<EntityFormHandle> {
    assertNoUntrustedAuthority(request);
    readAuthorityFromUrl("");
    if (request.applicationId !== this.options.context.applicationId) {
      throw new EntityFormError("application_mismatch", "The request application does not match the trusted context.");
    }
    if ((request.operation === "edit" || request.operation === "view") && !request.recordId) {
      throw new EntityFormError("invalid_request", "Edit and view require a record id.");
    }
    const auth = await this.options.authorize({ entityId: request.entityId, operation: request.operation, recordId: request.recordId });
    if (!auth.allowed) throw new EntityFormError("unauthorized", auth.reason ?? "The trusted context does not grant this entity operation.");
    const metadata = this.options.metadataFor(request.entityId);
    const presentation = resolvePresentation({
      operation: request.operation,
      platform: this.options.platform,
      entity: metadata,
      applicationDefaults: this.options.applicationDefaults,
      complexity: this.options.complexityFor?.(request.entityId, request.operation),
      workArea: this.options.workArea,
      remembered: this.options.rememberedFor?.(request.entityId, request.operation) ?? null
    });
    if (presentation.mode === "popup") return this.openPopup(request, presentation);
    const opened = await this.manager.open(toOpenInput(request, presentation));
    return {
      formInstanceId: opened.formInstanceId,
      workspaceId: this.workspaceId,
      container: opened.container === "in-app-fallback" ? "in-app-fallback" : "workspace",
      reusedForm: opened.reusedForm
    };
  }

  async close(formInstanceId: string): Promise<CloseGuard> {
    if (this.popups.has(formInstanceId)) {
      this.popups.delete(formInstanceId);
      this.options.popupHost.close(formInstanceId);
      return { status: "allowed" };
    }
    return this.manager.close(formInstanceId);
  }

  async save(formInstanceId: string): Promise<void> {
    if (this.popups.has(formInstanceId)) throw new EntityFormError("invalid_request", "Popup save stays with the existing popup host.");
    await this.manager.save(formInstanceId);
  }

  async focus(formInstanceId: string): Promise<void> {
    this.manager.focus(formInstanceId);
    const target = workspaceTargetName(this.options.context.applicationId);
    await this.options.adapter.focus(target);
  }

  private openPopup(request: EntityFormOpenRequest, presentation: ResolvedEntityPresentation): EntityFormHandle {
    if (presentation.windowSizingApplied || presentation.width !== 0) {
      throw new EntityFormError("invalid_request", "Popup mode cannot apply workspace window sizing.");
    }
    const formInstanceId = this.options.createId?.() ?? `popup-${++this.sequence}`;
    this.popups.add(formInstanceId);
    this.options.popupHost.open({
      formInstanceId,
      entityId: request.entityId,
      operation: request.operation,
      recordId: request.recordId
    });
    return { formInstanceId, workspaceId: this.workspaceId, container: "popup", reusedForm: false };
  }
}

export function assertNoUntrustedAuthority(request: object): void {
  const record = request as Record<string, unknown>;
  for (const key of ["tenantId", "accessToken", "connectionString", "password"]) {
    if (record[key] != null) throw new EntityFormError("untrusted_authority", "Browser-supplied authority fields are not accepted.");
  }
}

function toOpenInput(request: EntityFormOpenRequest, presentation: ResolvedEntityPresentation): OpenFormInput {
  return {
    entityId: request.entityId,
    operation: request.operation,
    recordId: request.recordId,
    parentContext: request.parentContext,
    reuseKey: request.reuseKey,
    title: request.title,
    initialValues: request.initialValues,
    presentation
  };
}

export class InWindowPopupHost implements PopupHost {
  readonly opened: { formInstanceId: string; entityId: string; operation: EntityFormOperation; recordId?: string }[] = [];

  open(request: { formInstanceId: string; entityId: string; operation: EntityFormOperation; recordId?: string }): void {
    this.opened.push(request);
  }

  close(formInstanceId: string): void {
    const index = this.opened.findIndex((item) => item.formInstanceId === formInstanceId);
    if (index >= 0) this.opened.splice(index, 1);
  }
}
