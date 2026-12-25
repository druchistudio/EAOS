import { useState, type KeyboardEvent } from "react";
import { Button, Select, Slider, TypographySettings } from "@eaos/ui";
import { ADMIN_LAYOUT_TEMPLATES, isAdminLayoutTemplateId, type AdminLayoutTemplateId } from "@eaos/ui/layout";
import { INTERFACE_ZOOM } from "@eaos/ui/runtime";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { useRouter } from "../router/Router";
import {
  removeFavourite,
  updatePanel,
  type FavouriteEntry,
  type FavouriteGroup,
  type FavouriteScope,
  type PanelAppearanceMode,
  type PanelPreferences,
  type PanelTab
} from "./store";
import { useFavouriteDocument } from "./use-favourite-document";

const tabs: readonly { id: PanelTab; label: string }[] = [
  { id: "actions", label: "Favourites" },
  { id: "settings", label: "Settings" },
  { id: "info", label: "Info" }
];

export interface ApplicationPanelIdentity {
  readonly tenant: string;
  readonly application: string;
  readonly firm?: string;
  readonly instance: string;
  readonly layoutTemplate?: string;
}

const themeDefinition = createDefaultThemeDefinition();

export function ApplicationFavouritesPanel({
  scope,
  identity,
  layoutTemplateId,
  onLayoutTemplate,
  layoutMessage,
  appearanceMode,
  themeId,
  typographyScale,
  interfaceZoom,
  appearanceSaving = false,
  appearanceError = null,
  onAppearanceChange
}: {
  scope: FavouriteScope;
  identity: ApplicationPanelIdentity;
  layoutTemplateId?: string;
  onLayoutTemplate?: (templateId: AdminLayoutTemplateId) => void;
  layoutMessage?: string | null;
  appearanceMode: PanelAppearanceMode;
  themeId: string;
  typographyScale: number;
  interfaceZoom: number;
  appearanceSaving?: boolean;
  appearanceError?: string | null;
  onAppearanceChange: (patch: Partial<PanelPreferences>) => void | Promise<void>;
}) {
  const document = useFavouriteDocument(scope);
  const { navigate } = useRouter();
  const [open, setOpen] = useState<"tasks" | "reports" | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const tab = document.panel.tab;

  function selectTab(next: PanelTab) {
    updatePanel(scope, { tab: next });
  }

  function onTabKey(event: KeyboardEvent<HTMLDivElement>) {
    const index = tabs.findIndex((item) => item.id === tab);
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
    selectTab(next.id);
    window.document.getElementById(`info-tab-${next.id}`)?.focus();
  }

  function toggle(section: "tasks" | "reports") {
    setOpen((current) => current === section ? null : section);
  }

  function openEntry(entry: FavouriteEntry) {
    if (!entry.path.startsWith("/")) {
      setMessage("This favourite is no longer available.");
      return;
    }
    setMessage(null);
    navigate(entry.path);
  }

  return (
    <>
      <div className="info-panel-tabs" role="tablist" aria-label="Info Panel" onKeyDown={onTabKey}>
        {tabs.map((item) => {
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              id={`info-tab-${item.id}`}
              type="button"
              role="tab"
              aria-selected={selected}
              aria-controls={`info-tabpanel-${item.id}`}
              tabIndex={selected ? 0 : -1}
              onClick={() => selectTab(item.id)}
            >
              {item.label}
            </button>
          );
        })}
      </div>
      <div className="info-panel-body" role="tabpanel" id={`info-tabpanel-${tab}`} aria-labelledby={`info-tab-${tab}`}>
        {tab === "actions" ? (
          <div className="eaos-favourites">
            <FavouriteSection
              id="tasks"
              label="Tasks"
              open={open === "tasks"}
              entries={document.tasks}
              empty="No tasks have been added."
              onToggle={() => toggle("tasks")}
              onOpen={openEntry}
              onRemove={(id) => removeFavourite(scope, "tasks", id)}
            />
            <FavouriteSection
              id="reports"
              label="Reports"
              open={open === "reports"}
              entries={document.reports}
              empty="No reports have been added."
              onToggle={() => toggle("reports")}
              onOpen={openEntry}
              onRemove={(id) => removeFavourite(scope, "reports", id)}
            />
            {message ? <p role="status">{message}</p> : null}
          </div>
        ) : null}
        {tab === "settings" ? (
          <ApplicationSettings
            appearanceMode={appearanceMode}
            themeId={themeId}
            typographyScale={typographyScale}
            interfaceZoom={interfaceZoom}
            layoutTemplateId={layoutTemplateId}
            onLayoutTemplate={onLayoutTemplate}
            layoutMessage={layoutMessage}
            appearanceSaving={appearanceSaving}
            appearanceError={appearanceError}
            onAppearanceChange={onAppearanceChange}
          />
        ) : null}
        {tab === "info" ? (
          <ApplicationInfo
            identity={identity}
            appearanceMode={appearanceMode}
            typographyScale={typographyScale}
            interfaceZoom={interfaceZoom}
          />
        ) : null}
      </div>
    </>
  );
}

function ApplicationSettings({
  appearanceMode,
  themeId,
  typographyScale,
  interfaceZoom,
  layoutTemplateId,
  onLayoutTemplate,
  layoutMessage,
  appearanceSaving,
  appearanceError,
  onAppearanceChange
}: {
  appearanceMode: PanelAppearanceMode;
  themeId: string;
  typographyScale: number;
  interfaceZoom: number;
  layoutTemplateId?: string;
  onLayoutTemplate?: (templateId: AdminLayoutTemplateId) => void;
  layoutMessage?: string | null;
  appearanceSaving: boolean;
  appearanceError: string | null;
  onAppearanceChange: (patch: Partial<PanelPreferences>) => void | Promise<void>;
}) {
  const selectedTheme = themeId === themeDefinition.themeId ? themeId : themeDefinition.themeId;
  const [saveError, setSaveError] = useState<string | null>(null);
  const feedback = saveError ?? appearanceError;
  async function save(patch: Partial<PanelPreferences>) {
    try {
      setSaveError(null);
      await onAppearanceChange(patch);
    } catch (reason) {
      setSaveError(reason instanceof Error ? reason.message : "The setting could not be saved.");
    }
  }
  return (
    <div className="info-panel-section">
      <h3 data-typography-role="section-title" className="info-setting-heading">Application Appearance</h3>
      {appearanceSaving ? <p data-typography-role="form-helper" className="notice" role="status">Saving…</p> : null}
      {feedback ? <p data-typography-role="form-error" className="notice error" role="alert">{feedback}</p> : null}
      <div className="info-setting">
        <label data-typography-role="form-label" htmlFor="application-layout-template">Admin Layout</label>
        <Select
          id="application-layout-template"
          value={layoutTemplateId && isAdminLayoutTemplateId(layoutTemplateId) ? layoutTemplateId : ADMIN_LAYOUT_TEMPLATES[0].id}
          style={{ width: "100%" }}
          disabled={!onLayoutTemplate}
          onValueChange={(value) => {
            if (onLayoutTemplate && isAdminLayoutTemplateId(value)) onLayoutTemplate(value);
          }}
        >
          {ADMIN_LAYOUT_TEMPLATES.map((template) => <option key={template.id} value={template.id}>{template.name}</option>)}
        </Select>
        {layoutMessage ? <p className="notice error" role="alert">{layoutMessage}</p> : null}
      </div>
      <div className="info-setting">
        <label data-typography-role="form-label" htmlFor="application-theme-mode">Theme Mode</label>
        <Select
          id="application-theme-mode"
          value={appearanceMode}
          style={{ width: "100%" }}
          onValueChange={(value) => void save({ appearanceMode: value as PanelAppearanceMode })}
        >
          <option value="light">Light</option>
          <option value="dark">Dark</option>
          <option value="system">System</option>
        </Select>
      </div>
      <div className="info-setting">
        <label data-typography-role="form-label" htmlFor="application-theme">Theme</label>
        <Select
          id="application-theme"
          value={selectedTheme}
          style={{ width: "100%" }}
          onValueChange={(value) => void save({ themeId: value })}
        >
          <option value={themeDefinition.themeId}>{themeDefinition.themeName}</option>
        </Select>
      </div>
      <Slider
        id="application-typography-scale"
        label="Global typography scale"
        min={0.6}
        max={3}
        step={0.1}
        value={typographyScale}
        onValueChange={(value) => void save({ typographyScale: value })}
      />
      <details className="info-setting info-setting--semantic-typography">
        <summary data-typography-role="section-title">Per-role typography preferences</summary>
        <TypographySettings
          title="Semantic text roles"
          description="Customize individual text sizes for your account in this application instance. These preferences override the global typography scale for the selected roles."
        />
      </details>
      <div className="info-setting">
        <Slider
          id="application-interface-zoom"
          label={`Interface Zoom (${interfaceZoom}%)`}
          min={INTERFACE_ZOOM.minimum}
          max={INTERFACE_ZOOM.maximum}
          step={INTERFACE_ZOOM.increment}
          value={interfaceZoom}
          onValueChange={(value) => void save({ interfaceZoom: value })}
        />
        <p className="info-setting-help">Adjust the overall application interface size.</p>
        <div className="info-setting-action">
          <Button
            type="button"
            variant="info"
            size="sm"
            loading={appearanceSaving && interfaceZoom === INTERFACE_ZOOM.defaultValue}
            onClick={() => void save({ interfaceZoom: INTERFACE_ZOOM.defaultValue })}
          >
            Reset to {INTERFACE_ZOOM.defaultValue}%
          </Button>
        </div>
      </div>
    </div>
  );
}

function ApplicationInfo({
  identity,
  appearanceMode,
  typographyScale,
  interfaceZoom
}: {
  identity: ApplicationPanelIdentity;
  appearanceMode: PanelAppearanceMode;
  typographyScale: number;
  interfaceZoom: number;
}) {
  return (
    <div className="info-panel-section">
      <dl className="info-list">
        <div>
          <dt>Tenant</dt>
          <dd>{identity.tenant}</dd>
        </div>
        <div>
          <dt>Application</dt>
          <dd>{identity.application}</dd>
        </div>
        {identity.firm ? (
          <div>
            <dt>Business / Firm</dt>
            <dd>{identity.firm}</dd>
          </div>
        ) : null}
        <div>
          <dt>Application instance</dt>
          <dd>{identity.instance}</dd>
        </div>
        <div>
          <dt>Theme mode</dt>
          <dd>{appearanceMode}</dd>
        </div>
        <div>
          <dt>Active theme</dt>
          <dd>{themeDefinition.themeName}</dd>
        </div>
        <div>
          <dt>Active typography</dt>
          <dd>{`${typographyScale}x`}</dd>
        </div>
        <div>
          <dt>Interface zoom</dt>
          <dd>{`${interfaceZoom}%`}</dd>
        </div>
        {identity.layoutTemplate ? (
          <div>
            <dt>Layout template</dt>
            <dd>{identity.layoutTemplate}</dd>
          </div>
        ) : null}
        <div>
          <dt>Environment</dt>
          <dd>Development</dd>
        </div>
        <div>
          <dt>Preference storage</dt>
          <dd>Per-user UserSetting (server) with browser cache</dd>
        </div>
      </dl>
    </div>
  );
}

function FavouriteSection({
  id,
  label,
  open,
  entries,
  empty,
  onToggle,
  onOpen,
  onRemove
}: {
  id: FavouriteGroup;
  label: string;
  open: boolean;
  entries: readonly FavouriteEntry[];
  empty: string;
  onToggle: () => void;
  onOpen: (entry: FavouriteEntry) => void;
  onRemove: (id: string) => void;
}) {
  const title = entries.length > 0 ? `${label} (${entries.length})` : label;
  return (
    <section className="eaos-favourite-section" data-favourite-section={id}>
      <button type="button" className="eaos-favourite-heading" aria-expanded={open} aria-controls={`favourite-${id}`} onClick={onToggle}>
        <span aria-hidden="true">{open ? "▾" : "▸"}</span>
        {title}
      </button>
      {open ? (
        <div id={`favourite-${id}`} className="eaos-favourite-list">
          {entries.length === 0 ? <p className="eaos-favourite-empty">{empty}</p> : null}
          {entries.map((entry) => (
            <div key={entry.id} className="eaos-favourite-row">
              <button type="button" className="eaos-favourite-link" onClick={() => onOpen(entry)}>
                <SectionIcon group={id} />
                <span>{entry.title}</span>
              </button>
              <button type="button" className="eaos-favourite-remove" aria-label={`Remove ${entry.title}`} onClick={() => onRemove(entry.id)}>×</button>
            </div>
          ))}
        </div>
      ) : null}
    </section>
  );
}

function SectionIcon({ group }: { group: FavouriteGroup }) {
  if (group === "reports") {
    return (
      <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
        <path d="M7 3h7l5 5v13H7z" /><path d="M14 3v5h5M9 13h6M9 17h6" />
      </svg>
    );
  }
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
      <rect x="6" y="4" width="12" height="16" rx="2" /><path d="M9 8h6M9 12h6M9 16h4" />
    </svg>
  );
}
