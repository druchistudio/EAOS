import type { EntityFormOperation } from "../presentation/model";
import type { ResolvedEntityPresentation } from "../presentation/resolve";

export interface WorkspaceFormRecord {
  formInstanceId: string;
  identityKey: string;
  entityId: string;
  operation: EntityFormOperation;
  recordId?: string;
  parentContext?: string;
  title: string;
  displayName?: string;
  dirty: boolean;
  saving: boolean;
  values: Record<string, unknown>;
  error?: string;
  presentation: ResolvedEntityPresentation;
}

export type CloseGuard =
  | { status: "allowed" }
  | { status: "confirm"; dirtyIds: string[] }
  | { status: "blocked"; reason: "save-in-progress" };

export class WorkspaceLifecycleManager {
  requestCloseForm(form: WorkspaceFormRecord | undefined): CloseGuard {
    if (!form) return { status: "allowed" };
    if (form.saving) return { status: "blocked", reason: "save-in-progress" };
    if (form.dirty) return { status: "confirm", dirtyIds: [form.formInstanceId] };
    return { status: "allowed" };
  }

  requestCloseWorkspace(forms: readonly WorkspaceFormRecord[]): CloseGuard {
    if (forms.some((form) => form.saving)) return { status: "blocked", reason: "save-in-progress" };
    const dirtyIds = forms.filter((form) => form.dirty).map((form) => form.formInstanceId);
    if (dirtyIds.length > 0) return { status: "confirm", dirtyIds };
    return { status: "allowed" };
  }
}
