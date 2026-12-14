import { useState, useSyncExternalStore, type KeyboardEvent } from "react";
import { Button, Select, Slider } from "@eaos/ui";
import { ADMIN_LAYOUT_TEMPLATES, layoutTemplateById, type AdminLayoutTemplateId } from "@eaos/ui/layout";
import {
  STUDIO_RELEASE,
  getRegisteredQuickActions,
  subscribeQuickActions,
  typographyLabel,
  type InfoPanelTab
} from "./admin-preferences";
import { RUNTIME_THEMES, type RuntimeAppearanceMode } from "./runtime-theme";
import { useAdminLayout } from "./admin-layout-context";
import type { AdminThemeCatalogue } from "../theme-builder/theme-catalogue-state";

function publishedThemes(catalogue: AdminThemeCatalogue) {
  return catalogue.online ? catalogue.themes.filter((theme) => theme.lifecycle === "Published" && theme.applicability === "admin") : [];
}

function themeSelectionOptions(catalogue: AdminThemeCatalogue) {
  const published = publishedThemes(catalogue);
  if (published.length > 0) return published.map((theme) => ({ themeKey: theme.themeKey, name: theme.name }));
  return RUNTIME_THEMES.map((theme) => ({ themeKey: theme.id, name: theme.name }));
}

const tabs: readonly { id: InfoPanelTab; label: string }[] = [
  { id: "actions", label: "Favourites" },
  { id: "settings", label: "Settings" },
  { id: "info", label: "Info" }
];

export function AdminInfoPanel() {
  const layout = useAdminLayout();
  const registered = useSyncExternalStore(subscribeQuickActions, getRegisteredQuickActions, getRegisteredQuickActions);
  const actions = [...layout.quickActions, ...registered];

  function onTabKey(event: KeyboardEvent<HTMLDivElement>) {
    const index = tabs.findIndex((tab) => tab.id === layout.infoTab);
    const nextIndex = event.key === "ArrowRight" || event.key === "ArrowDown"
      ? (index + 1) % tabs.length
      : event.key === "ArrowLeft" || event.key === "ArrowUp"
        ? (index - 1 + tabs.length) % tabs.length
        : event.key === "Home"
          ? 0
          : event.key === "End"
            ? tabs.length - 1
            : null;
    if (nextIndex === null) return;
    event.preventDefault();
    const next = tabs[nextIndex];
    layout.setInfoTab(next.id);
    document.getElementById(`info-tab-${next.id}`)?.focus();
  }

  return (
    <>
      <div className="info-panel-tabs" role="tablist" aria-label="Info Panel" onKeyDown={onTabKey}>
        {tabs.map((tab) => {
          const selected = layout.infoTab === tab.id;
          return (
            <button
              key={tab.id}
              id={`info-tab-${tab.id}`}
              type="button"
              role="tab"
              aria-selected={selected}
              aria-controls={`info-tabpanel-${tab.id}`}
              tabIndex={selected ? 0 : -1}
              onClick={() => layout.setInfoTab(tab.id)}
            >
              {tab.label}
            </button>
          );
        })}
      </div>
      <div
        className="info-panel-body"
        data-region="info-panel-body"
        role="tabpanel"
        id={`info-tabpanel-${layout.infoTab}`}
        aria-labelledby={`info-tab-${layout.infoTab}`}
      >
        {layout.infoTab === "actions" && <QuickActions actions={actions} />}
        {layout.infoTab === "settings" && <SettingsTab />}
        {layout.infoTab === "info" && <InfoTab />}
      </div>
    </>
  );
}

function QuickActions({ actions }: { actions: ReadonlyArray<{ id: string; label: string; description: string; onSelect: () => void }> }) {
  return (
    <div className="info-panel-section">
      {actions.length === 0 && <p className="info-note">No admin actions are registered.</p>}
      <div className="quick-action-grid">
        {actions.map((action) => (
          <Button key={action.id} type="button" variant="outline" className="quick-action" onClick={action.onSelect}>
            <strong>{action.label}</strong>
            <small>{action.description}</small>
          </Button>
        ))}
      </div>
    </div>
  );
}

function SettingsTab() {
  const layout = useAdminLayout();
  const [publishing, setPublishing] = useState(false);
  const preview = layoutTemplateById(layout.layoutTemplateId);
  const published = layout.layoutTemplateId === layout.publishedTemplateId;
  return (
    <div className="info-panel-section">
      <div className="info-setting">
        <label htmlFor="admin-runtime-mode">Theme Mode</label>
        <Select
          id="admin-runtime-mode"
          value={layout.appearanceMode}
          style={{ width: "100%" }}
          onValueChange={(value) => layout.setAppearanceMode(value as RuntimeAppearanceMode)}
        >
          <option value="light">Light</option>
          <option value="dark">Dark</option>
          <option value="system">System</option>
        </Select>
      </div>
      <div className="info-setting">
        <label htmlFor="admin-runtime-theme">Theme</label>
        <Select
          id="admin-runtime-theme"
          value={layout.themeDefinitionId}
          style={{ width: "100%" }}
          onValueChange={(value) => layout.setThemeDefinitionId(value)}
        >
          {themeSelectionOptions(layout.themeCatalogue).map((theme) => <option key={theme.themeKey} value={theme.themeKey}>{theme.name}</option>)}
        </Select>
      </div>
      <Slider
        id="admin-layout-typography-scale"
        label="Typography"
        min={0.6}
        max={3}
        step={0.1}
        value={layout.typographyScale}
        onValueChange={(value) => layout.setTypographyScale(value)}
      />
      <h3>Layout template</h3>
      <label className="info-note" htmlFor="admin-layout-template">Layout template</label>
      <select
        id="admin-layout-template"
        aria-label="Layout template"
        value={layout.layoutTemplateId}
        onChange={(event) => layout.setLayoutTemplateId(event.currentTarget.value as AdminLayoutTemplateId)}
      >
        {ADMIN_LAYOUT_TEMPLATES.map((template) => (
          <option key={template.id} value={template.id}>{template.name}</option>
        ))}
      </select>
      <div className="layout-template-preview" data-layout-template={preview.id} aria-label={`${preview.name} preview`}>
        <span className="preview-top" />
        <span className={preview.navigation === "horizontal" ? "preview-nav preview-nav-horizontal" : `preview-nav${preview.sidebar.defaultCollapsed ? " preview-nav-compact" : ""}`} />
        <span className="preview-main" />
        {preview.rightPanel.visible ? <span className="preview-side" /> : null}
        <span className="preview-foot" />
      </div>
      <p className="info-note">{published ? "This preview matches the published layout." : "This preview is a draft. Publish it to store admin.layout.template."}</p>
      <Button
        type="button"
        action="save"
        disabled={publishing || published}
        onClick={() => {
          setPublishing(true);
          void layout.publishLayoutTemplate(layout.layoutTemplateId).finally(() => setPublishing(false));
        }}
      >
        {publishing ? "Publishing layout" : "Publish layout"}
      </Button>
      <Button type="button" variant="outline" disabled={published} onClick={layout.revertLayoutTemplate}>
        Revert layout
      </Button>
      {layout.layoutTemplateMessage ? <p className="info-note" role="alert">{layout.layoutTemplateMessage}</p> : null}
      <h3>Layout</h3>
      <Button type="button" variant="secondary" onClick={layout.toggleNavigation}>
        {layout.collapsed ? "Expand sidebar" : "Collapse sidebar"}
      </Button>
      <p className="info-note">
        Theme mode and theme selection are stored in this browser under eaos.studio.adminLayout.preferences.v1.
        This is not a saved server configuration and it is not synced across devices.
        Editing a theme in Theme Designer does not change this selection.
      </p>
    </div>
  );
}

function InfoTab() {
  const layout = useAdminLayout();
  return (
    <div className="info-panel-section">
      <h3>Current context</h3>
      <dl className="info-list">
        <div>
          <dt>Application</dt>
          <dd>DruChi Studio</dd>
        </div>
        <div>
          <dt>Page</dt>
          <dd>{layout.section}</dd>
        </div>
        <div>
          <dt>Active theme</dt>
          <dd>{layout.activeThemeLabel}</dd>
        </div>
        <div>
          <dt>Theme mode</dt>
          <dd>{layout.appearanceMode}</dd>
        </div>
        <div>
          <dt>Active typography</dt>
          <dd>{typographyLabel(layout.typographyScale)}</dd>
        </div>
        <div>
          <dt>Layout template</dt>
          <dd>{layout.layoutTemplateId}</dd>
        </div>
        <div>
          <dt>Published layout</dt>
          <dd>{layout.publishedTemplateId}</dd>
        </div>
        <div>
          <dt>Sidebar</dt>
          <dd>{layout.collapsed ? "Collapsed" : "Expanded"}</dd>
        </div>
        <div>
          <dt>Info Panel</dt>
          <dd>Open</dd>
        </div>
        <div>
          <dt>Release</dt>
          <dd>{STUDIO_RELEASE}</dd>
        </div>
        <div>
          <dt>Environment</dt>
          <dd>Development</dd>
        </div>
        <div>
          <dt>Preference storage</dt>
          <dd>This browser only</dd>
        </div>
      </dl>
    </div>
  );
}
