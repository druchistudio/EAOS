import { useSyncExternalStore, type KeyboardEvent } from "react";
import { X } from "lucide-react";
import { Button, RadioGroup } from "@eaos/ui";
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

function themeSelectionNote(catalogue: AdminThemeCatalogue) {
  if (publishedThemes(catalogue).length > 0) return "Published themes from the theme catalogue.";
  if (catalogue.online) return "No published theme is available yet. The shell is using the built-in EAOS Admin Default.";
  return RUNTIME_THEMES[0]?.description ?? "";
}

const tabs: readonly { id: InfoPanelTab; label: string }[] = [
  { id: "actions", label: "Quick Actions" },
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
    <aside
      id="admin-info-panel"
      className={`admin-info-panel ${layout.infoOpen ? "is-open" : ""}`}
      data-region="info-panel"
      hidden={!layout.infoOpen}
      aria-labelledby="info-panel-title"
    >
      <div className="info-panel-header">
        <h2 id="info-panel-title">Info Panel</h2>
        <button
          ref={layout.infoCloseRef}
          type="button"
          className="icon-btn"
          aria-label="Close info panel"
          onClick={layout.closeInfo}
        >
          <X size={18} />
        </button>
      </div>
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
    </aside>
  );
}

function QuickActions({ actions }: { actions: ReadonlyArray<{ id: string; label: string; description: string; onSelect: () => void }> }) {
  return (
    <div className="info-panel-section">
      <h3>Quick Actions</h3>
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
  return (
    <div className="info-panel-section">
      <h3>Appearance</h3>
      <RadioGroup
        name="admin-runtime-mode"
        label="Theme Mode"
        value={layout.appearanceMode}
        onValueChange={(value) => layout.setAppearanceMode(value as RuntimeAppearanceMode)}
        options={[
          { value: "light", label: "Light" },
          { value: "dark", label: "Dark" },
          { value: "system", label: "System" }
        ]}
      />
      <label className="info-note" htmlFor="admin-runtime-theme">Admin Theme</label>
      <p className="info-note">{layout.activeThemeLabel}. {themeSelectionNote(layout.themeCatalogue)}</p>
      <select
        id="admin-runtime-theme"
        value={layout.themeDefinitionId}
        onChange={(event) => layout.setThemeDefinitionId(event.currentTarget.value)}
      >
        {themeSelectionOptions(layout.themeCatalogue).map((theme) => <option key={theme.themeKey} value={theme.themeKey}>{theme.name}</option>)}
      </select>
      <h3>Page typography</h3>
      <p className="info-note">Active typography: {layout.activeTypographyLabel}. This scales type only.</p>
      <label className="info-note" htmlFor="admin-layout-typography-scale">
        Typography scale
        <input
          id="admin-layout-typography-scale"
          type="number"
          min={0.6}
          max={3}
          step={0.1}
          value={layout.typographyScale}
          onChange={(event) => layout.setTypographyScale(Number(event.currentTarget.value))}
        />
      </label>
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
