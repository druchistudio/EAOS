import { useEffect, useRef, useSyncExternalStore, type KeyboardEvent as ReactKeyboardEvent, type ReactNode } from "react";
import { Button } from "@eaos/ui";
import type { EntityWorkspaceManager, WorkspaceSnapshot } from "../workspace/manager";
import type { WorkspaceFormRecord } from "../workspace/lifecycle";

export function useWorkspaceSnapshot(manager: EntityWorkspaceManager): WorkspaceSnapshot {
  return useSyncExternalStore(manager.subscribe, manager.getSnapshot, manager.getSnapshot);
}

export function WorkspaceShell({
  snapshot,
  onActivate,
  onCloseForm,
  onCloseWorkspace,
  onSave,
  onSaveAndClose,
  onAddAnother,
  onCancel,
  onDiscard,
  onConfirmSave,
  renderForm,
  titleActions
}: {
  snapshot: WorkspaceSnapshot;
  onActivate: (formInstanceId: string) => void;
  onCloseForm: (formInstanceId: string) => void;
  onCloseWorkspace: () => void;
  onSave: (formInstanceId: string) => void;
  onSaveAndClose: (formInstanceId: string) => void;
  onAddAnother: (formInstanceId: string) => void;
  onCancel: () => void;
  onDiscard: () => void;
  onConfirmSave: () => void;
  renderForm: (form: WorkspaceFormRecord) => ReactNode;
  titleActions?: ReactNode;
}) {
  const active = snapshot.forms.find((form) => form.formInstanceId === snapshot.activeFormId) ?? null;
  const chrome = active?.presentation;
  const sidebar = chrome?.sidebar ?? "hidden";
  const header = chrome?.applicationHeader ?? "compact";
  const layout = chrome?.layout ?? "constrained";
  return (
    <section className="eaos-workspace" data-eaos-workspace="true" data-layout={layout} data-sidebar={sidebar} data-header={header} aria-label="Entity workspace">
      <style>{workspaceCss}</style>
      {sidebar !== "hidden" ? <aside className={sidebar === "compact" ? "eaos-sidebar is-compact" : "eaos-sidebar"} aria-label="Workspace sidebar">Workspace</aside> : null}
      <div className="eaos-workspace-main">
        {active ? <WorkspaceTitleBar form={active} onClose={onCloseWorkspace} titleActions={titleActions} /> : null}
        {snapshot.forms.length === 0 ? (
          <p className="eaos-empty">No production entity definitions are registered. Plugins open forms through the shared entity form service.</p>
        ) : null}
        <div className="eaos-forms" style={layout === "constrained" && chrome ? { maxWidth: chrome.contentWidth || undefined } : undefined}>
          {snapshot.forms.map((form) => (
            <EntityFormHost
              key={form.formInstanceId}
              form={form}
              active={form.formInstanceId === snapshot.activeFormId}
              informationBar={informationMode(form)}
            >
              {renderForm(form)}
            </EntityFormHost>
          ))}
        </div>
        {active && active.operation !== "view" ? (
          <EntityFormToolbar
            operation={active.operation}
            saving={active.saving}
            onSave={() => onSave(active.formInstanceId)}
            onSaveAndClose={() => onSaveAndClose(active.formInstanceId)}
            onAddAnother={() => onAddAnother(active.formInstanceId)}
            onCancel={() => onCloseForm(active.formInstanceId)}
          />
        ) : null}
      </div>
      {snapshot.guard?.kind === "form" ? <UnsavedChangesDialog onSave={onConfirmSave} onDiscard={onDiscard} onCancel={onCancel} /> : null}
      {snapshot.guard?.kind === "workspace" ? <WorkspaceCloseDialog dirtyCount={snapshot.guard.dirtyIds.length} onSave={onConfirmSave} onDiscard={onDiscard} onCancel={onCancel} /> : null}
    </section>
  );
}

export function workspaceActionTitle(operation: string, displayName?: string): string {
  const action = operation === "create" ? "New" : operation === "edit" ? "Edit" : operation === "view" ? "View" : operation;
  const name = displayName?.trim() ?? "";
  return name.length > 0 ? `${action} - ${name}` : action;
}

export function WorkspaceTitleBar({ form, onClose, titleActions }: { form: WorkspaceFormRecord; onClose: () => void; titleActions?: ReactNode }) {
  const title = workspaceActionTitle(form.operation, form.displayName);
  return (
    <header className="eaos-titlebar">
      <h1 title={title}>{title}</h1>
      {titleActions}
      <Button variant="danger" size="lg" aria-label="Close Entity Workspace" onClick={onClose}>X</Button>
    </header>
  );
}

export function WorkspaceHeader({ title, density, onClose }: { title: string; density: "hidden" | "compact" | "full"; onClose: () => void }) {
  if (density === "hidden") return null;
  return (
    <header className={density === "full" ? "eaos-workspace-header is-full" : "eaos-workspace-header"}>
      <strong>{title}</strong>
      <Button variant="danger" size="lg" aria-label="Close Entity Workspace" onClick={onClose}>X</Button>
    </header>
  );
}

export function WorkspaceTabBar({
  forms,
  activeFormId,
  onActivate,
  onCloseForm
}: {
  forms: readonly WorkspaceFormRecord[];
  activeFormId: string | null;
  onActivate: (formInstanceId: string) => void;
  onCloseForm: (formInstanceId: string) => void;
}) {
  return (
    <div className="eaos-tabs" role="tablist" aria-label="Open forms" onKeyDown={(event) => onTabKey(event, forms, activeFormId, onActivate)}>
      {forms.map((form) => (
        <div key={form.formInstanceId} className="eaos-tab">
          <button type="button" role="tab" aria-selected={form.formInstanceId === activeFormId} onClick={() => onActivate(form.formInstanceId)}>
            {form.title}
            {form.dirty ? <span aria-label="unsaved"> *</span> : null}
          </button>
          <Button variant="ghost" aria-label={`Close ${form.title}`} onClick={() => onCloseForm(form.formInstanceId)}>×</Button>
        </div>
      ))}
    </div>
  );
}

export function WorkspaceSwitcher({
  forms,
  activeFormId,
  onActivate
}: {
  forms: readonly WorkspaceFormRecord[];
  activeFormId: string | null;
  onActivate: (formInstanceId: string) => void;
}) {
  if (forms.length === 0) return null;
  return (
    <div className="eaos-switcher">
      <select aria-label="Workspace form switcher" value={activeFormId ?? ""} onChange={(event) => onActivate(event.target.value)}>
        {forms.map((form) => (
          <option key={form.formInstanceId} value={form.formInstanceId}>{form.title}{form.dirty ? " *" : ""}</option>
        ))}
      </select>
    </div>
  );
}

export function EntityFormHeader({ title, operation }: { title: string; operation: string }) {
  return <div className="eaos-form-header"><h1>{title}</h1><span>{operation}</span></div>;
}

export function EntityInformationBar({
  presentation,
  entityId,
  recordId
}: {
  presentation: WorkspaceFormRecord["presentation"];
  entityId: string;
  recordId?: string;
}) {
  const mode = presentation.layout === "fullscreen" || presentation.layout === "bottom-sheet" ? presentation.mobileInformationBar : presentation.informationBar;
  if (presentation.informationBar === "hidden" || mode === "hidden") return null;
  return (
    <section className="eaos-info" data-information-bar={mode} aria-label="Record information">
      {mode === "collapsible" ? <details><summary>{entityId}</summary><p>{recordId ?? "New record"}</p></details> : <p>{entityId}{recordId ? ` · ${recordId}` : ""}</p>}
    </section>
  );
}

export function EntityFormToolbar({
  operation,
  saving,
  onSave,
  onSaveAndClose,
  onAddAnother,
  onCancel
}: {
  operation: string;
  saving: boolean;
  onSave: () => void;
  onSaveAndClose: () => void;
  onAddAnother: () => void;
  onCancel: () => void;
}) {
  return (
    <div className="eaos-action-footer" role="toolbar" aria-label="Entity form actions">
      {operation !== "view" ? <Button variant="success" disabled={saving} onClick={onSave}>Save</Button> : null}
      {operation !== "view" ? <Button variant="success" disabled={saving} onClick={onSaveAndClose}>Save and Close</Button> : null}
      {operation === "create" ? <Button variant="success" disabled={saving} onClick={onAddAnother}>Save and New</Button> : null}
      <Button variant="danger" disabled={saving} onClick={onCancel}>Cancel</Button>
    </div>
  );
}

export function EntityFormHost({
  form,
  active,
  informationBar,
  children
}: {
  form: WorkspaceFormRecord;
  active: boolean;
  informationBar?: string;
  children: ReactNode;
}) {
  return (
    <div
      className="eaos-form-host"
      hidden={!active}
      role="tabpanel"
      aria-label={form.title}
      data-dirty={form.dirty ? "true" : "false"}
      data-information-bar={informationBar}
    >
      {form.error ? <p role="alert">{form.error}</p> : null}
      {children}
    </div>
  );
}

export function EntityFormFooter({ operation, actions }: { operation: string; actions: "sticky-bottom" | "inline" }) {
  return <footer className={actions === "sticky-bottom" ? "eaos-footer is-sticky" : "eaos-footer"} data-operation={operation}>Primary actions stay available.</footer>;
}

export function UnsavedChangesDialog({ onSave, onDiscard, onCancel }: { onSave: () => void; onDiscard: () => void; onCancel: () => void }) {
  return (
    <DialogFrame label="Unsaved changes" title="Save changes before closing?" onClose={onCancel}>
      <div className="eaos-dialog-actions">
        <Button action="save" onClick={onSave}>Save</Button>
        <Button variant="outline" onClick={onDiscard}>Discard</Button>
        <Button action="cancel" onClick={onCancel}>Cancel</Button>
      </div>
    </DialogFrame>
  );
}

export function WorkspaceCloseDialog({ dirtyCount, onSave, onDiscard, onCancel }: { dirtyCount: number; onSave: () => void; onDiscard: () => void; onCancel: () => void }) {
  const title = `Close ${dirtyCount} unsaved form${dirtyCount === 1 ? "" : "s"}?`;
  return (
    <DialogFrame label="Close workspace" title={title} onClose={onCancel}>
      <div className="eaos-dialog-actions">
        <Button action="save" onClick={onSave}>Save</Button>
        <Button variant="outline" onClick={onDiscard}>Discard</Button>
        <Button action="cancel" onClick={onCancel}>Cancel</Button>
      </div>
    </DialogFrame>
  );
}

function DialogFrame({ label, title, onClose, children }: { label: string; title: string; onClose: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  const onCloseRef = useRef(onClose);
  onCloseRef.current = onClose;
  useEffect(() => {
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    ref.current?.focus();
    function onKey(event: KeyboardEvent) {
      if (event.key !== "Escape") return;
      event.preventDefault();
      onCloseRef.current();
    }
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("keydown", onKey);
      previous?.focus();
    };
  }, []);
  return (
    <div ref={ref} role="dialog" aria-modal="true" aria-label={label} className="eaos-dialog" tabIndex={-1}>
      <div className="eaos-dialog-title">
        <h2>{title}</h2>
        <Button action="close" size="sm" aria-label="Close" title="Close" onClick={onClose}>×</Button>
      </div>
      {children}
    </div>
  );
}

function informationMode(form: WorkspaceFormRecord): string | undefined {
  const presentation = form.presentation;
  const mode = presentation.layout === "fullscreen" || presentation.layout === "bottom-sheet" ? presentation.mobileInformationBar : presentation.informationBar;
  if (presentation.informationBar === "hidden" || mode === "hidden") return undefined;
  return mode;
}

function onTabKey(event: ReactKeyboardEvent<HTMLDivElement>, forms: readonly WorkspaceFormRecord[], activeFormId: string | null, onActivate: (id: string) => void): void {
  if (event.key !== "ArrowRight" && event.key !== "ArrowLeft") return;
  const index = forms.findIndex((form) => form.formInstanceId === activeFormId);
  if (index < 0) return;
  const next = event.key === "ArrowRight" ? (index + 1) % forms.length : (index - 1 + forms.length) % forms.length;
  const form = forms[next];
  if (form) onActivate(form.formInstanceId);
}

const workspaceCss = `
.eaos-workspace { display: flex; height: 100%; min-height: 0; max-height: 100%; overflow: hidden; background: var(--color-background, #fff); color: var(--color-foreground, #111111); font-size: var(--eaos-role-primary-content-text-size, var(--eaos-font-body, 1rem)); line-height: var(--eaos-role-primary-content-text-line-height, 1.5); }
.eaos-workspace[data-layout="fill"], .eaos-workspace[data-layout="fullscreen"], .eaos-workspace[data-layout="maximized"] { height: 100dvh; max-height: 100dvh; min-height: 0; }
.eaos-workspace[data-layout="constrained"] .eaos-forms { margin-inline: auto; }
.eaos-sidebar { width: 220px; padding: 16px; border-right: 1px solid var(--color-input, #d5deea); min-height: 0; overflow: auto; }
.eaos-sidebar.is-compact { width: 72px; }
.eaos-workspace-main { flex: 1 1 auto; min-width: 0; min-height: 0; display: flex; flex-direction: column; overflow: hidden; }
.eaos-titlebar { flex: 0 0 auto; display: flex; align-items: center; gap: 0.75rem; min-width: 0; padding: 0.5rem 0.75rem; background: var(--color-surface, var(--color-background)); color: var(--color-foreground); border-bottom: 1px solid var(--color-input); }
.eaos-titlebar h1 { flex: 1 1 auto; min-width: 0; margin: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-family: var(--eaos-role-panel-title-text-family, inherit); font-size: var(--eaos-role-panel-title-text-size, 1.125rem); font-weight: 600; line-height: var(--eaos-role-panel-title-text-line-height, 1.3); letter-spacing: var(--eaos-role-panel-title-text-spacing, 0em); }
.eaos-switcher { flex: 0 0 auto; padding: 8px 16px; }
.eaos-switcher select { font-size: var(--eaos-role-input-text-size, var(--eaos-font-body, 1rem)); max-width: 100%; }
.eaos-forms { flex: 1 1 auto; min-height: 0; width: 100%; overflow: auto; overscroll-behavior: contain; padding: 16px 16px 24px; -webkit-overflow-scrolling: touch; }
.eaos-form-host { min-width: 0; }
.eaos-action-footer { flex: 0 0 auto; display: flex; flex-wrap: wrap; gap: 8px; align-items: center; padding: 12px 16px calc(12px + env(safe-area-inset-bottom)); border-top: 1px solid var(--color-input, #d5deea); background: var(--color-background, #fff); position: sticky; bottom: 0; z-index: 2; }
.eaos-form-host h2, .eaos-form-host h3 { font-size: var(--eaos-role-section-header-text-size, 1.125rem); line-height: var(--eaos-role-section-header-text-line-height, 1.4); font-weight: var(--eaos-role-section-header-text-weight, 600); }
.eaos-form-host h4 { font-size: var(--eaos-role-section-header-text-size, 1rem); line-height: var(--eaos-role-section-header-text-line-height, 1.4); }
.eaos-form-host label, .eaos-form-host .section-note, .eaos-form-host .diagnostic-list, .eaos-form-host .diagnostic-list li { font-size: var(--eaos-role-form-label-text-size, var(--eaos-font-body, 1rem)); line-height: var(--eaos-role-form-label-text-line-height, 1.4); }
.eaos-form-host label { font-family: var(--eaos-role-form-label-text-family, inherit); font-weight: var(--eaos-role-form-label-text-weight, 500); letter-spacing: var(--eaos-role-form-label-text-spacing, 0em); }
.eaos-form-host input, .eaos-form-host select, .eaos-form-host textarea { font-size: var(--eaos-role-input-text-size, var(--eaos-font-body, 1rem)); line-height: var(--eaos-role-input-text-line-height, 1.5); }
.eaos-form-host th { font-size: var(--eaos-role-table-header-text-size, 0.875rem); }
.eaos-form-host td { font-size: var(--eaos-role-table-cell-text-size, 1rem); }
.eaos-form-host .field-error, .eaos-form-host [role="alert"] { font-size: var(--eaos-role-helper-text-size, 0.875rem); }
.eaos-dialog { position: fixed; inset: auto 16px 16px 16px; padding: 0 0 16px; border: 1px solid var(--color-input, #d5deea); background: var(--color-surface, #fff); color: var(--color-foreground, #111111); z-index: 40; max-height: calc(100dvh - 32px); overflow: auto; }
.eaos-dialog-title { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 8px 12px; background: var(--color-surface, #ffffff); color: var(--color-foreground, #111111); border-bottom: 1px solid var(--color-input, #d5deea); }
.eaos-dialog-title h2 { margin: 0; font-size: var(--eaos-role-panel-title-text-size, 1.125rem); }
.eaos-dialog-actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; padding: 0 16px; }
.eaos-empty { padding: 16px; }
`;
