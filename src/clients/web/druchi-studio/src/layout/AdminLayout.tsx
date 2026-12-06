import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from "react";
import { isTypographyScale } from "@eaos/design-tokens";
import { ThemeProvider } from "@eaos/ui";
import { AdminInfoPanel } from "./AdminInfoPanel";
import { AdminSidebar } from "./AdminSidebar";
import { AdminStatusBar } from "./AdminStatusBar";
import { AdminTopBar } from "./AdminTopBar";
import {
  readAdminLayoutPreferences,
  typographyLabel,
  writeAdminLayoutPreferences,
  type AdminLayoutPreferences,
  type AdminThemeId,
  type InfoPanelTab,
  type QuickAction,
  type StudioThemeTokens
} from "./admin-preferences";
import {
  resolveRuntimeAppearance,
  resolveRuntimeProfile,
  runtimeThemeById,
  shellStyle,
  systemPrefersDark,
  withRuntimeTypographyScale,
  type RuntimeAppearanceMode
} from "./runtime-theme";
import { AdminLayoutProvider, type AdminNavGroup } from "./admin-layout-context";
import { useAdminThemeCatalogue } from "../theme-builder/theme-catalogue-state";
import "./admin-layout.css";

function isCompactViewport() {
  return typeof window.matchMedia === "function" && window.matchMedia("(max-width: 900px)").matches;
}

export function AdminLayout({
  section,
  groups,
  onNavigate,
  tokens,
  saved,
  quickActions,
  children
}: {
  section: string;
  groups: readonly AdminNavGroup[];
  onNavigate: (sectionId: string) => void;
  tokens: StudioThemeTokens;
  saved: boolean;
  quickActions: readonly QuickAction[];
  children: ReactNode;
}) {
  const [preferences, setPreferences] = useState<AdminLayoutPreferences>(readAdminLayoutPreferences);
  const themeCatalogue = useAdminThemeCatalogue();
  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const [compact, setCompact] = useState(isCompactViewport);
  const [prefersDark, setPrefersDark] = useState(systemPrefersDark);
  const infoToggleRef = useRef<HTMLButtonElement>(null);
  const infoCloseRef = useRef<HTMLButtonElement>(null);
  const focusIntent = useRef<"open" | "close" | null>(null);

  useEffect(() => {
    writeAdminLayoutPreferences(preferences);
  }, [preferences]);

  useEffect(() => {
    if (!themeCatalogue.online || !themeCatalogue.assignmentThemeKey) return;
    if (preferences.themeDefinitionId === themeCatalogue.assignmentThemeKey) return;
    setPreferences((current) => ({ ...current, themeDefinitionId: themeCatalogue.assignmentThemeKey! }));
  }, [preferences.themeDefinitionId, themeCatalogue.assignmentThemeKey, themeCatalogue.online]);

  useEffect(() => {
    if (!themeCatalogue.online || themeCatalogue.assignmentThemeKey) return;
    if (!themeCatalogue.publishedDefinition(preferences.themeDefinitionId)) return;
    void themeCatalogue.selectPublished(preferences.themeDefinitionId).catch(() => undefined);
  }, [preferences.themeDefinitionId, themeCatalogue.assignmentThemeKey, themeCatalogue.online, themeCatalogue.revision]);

  useEffect(() => {
    if (typeof window.matchMedia !== "function") return;
    const media = window.matchMedia("(prefers-color-scheme: dark)");
    const onChange = () => setPrefersDark(media.matches);
    onChange();
    media.addEventListener("change", onChange);
    return () => media.removeEventListener("change", onChange);
  }, []);

  useEffect(() => {
    if (typeof window.matchMedia !== "function") return;
    const media = window.matchMedia("(max-width: 900px)");
    const onChange = () => {
      setCompact(media.matches);
      if (!media.matches) setMobileNavOpen(false);
    };
    onChange();
    media.addEventListener("change", onChange);
    return () => media.removeEventListener("change", onChange);
  }, []);

  useEffect(() => {
    if (focusIntent.current === "open") infoCloseRef.current?.focus();
    if (focusIntent.current === "close") infoToggleRef.current?.focus();
    focusIntent.current = null;
  }, [preferences.infoPanelOpen]);

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key !== "Escape") return;
      if (preferences.infoPanelOpen) {
        focusIntent.current = "close";
        setPreferences((current) => ({ ...current, infoPanelOpen: false }));
      } else if (mobileNavOpen) {
        setMobileNavOpen(false);
      }
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [preferences.infoPanelOpen, mobileNavOpen]);

  function update(patch: Partial<AdminLayoutPreferences>) {
    setPreferences((current) => ({ ...current, ...patch }));
  }

  const publishedDefinition = themeCatalogue.online ? themeCatalogue.publishedDefinition(preferences.themeDefinitionId) : null;
  const assignedDefinition = themeCatalogue.online && themeCatalogue.assignmentThemeKey ? themeCatalogue.publishedDefinition(themeCatalogue.assignmentThemeKey) : null;
  const resolvedDefinition = publishedDefinition ?? assignedDefinition;
  const selectedTheme = resolvedDefinition
    ? { id: resolvedDefinition.themeId, name: resolvedDefinition.themeName, description: resolvedDefinition.description, theme: resolvedDefinition }
    : runtimeThemeById(preferences.themeDefinitionId);
  const appearance = resolveRuntimeAppearance(preferences.appearanceMode, prefersDark);
  const profile = withRuntimeTypographyScale(
    resolveRuntimeProfile(selectedTheme.theme, preferences.appearanceMode, prefersDark),
    preferences.typographyScale
  );

  const value = {
    section,
    groups,
    onNavigate,
    collapsed: preferences.sidebarCollapsed,
    mobileNavOpen,
    compact,
    toggleNavigation() {
      if (isCompactViewport()) setMobileNavOpen((open) => !open);
      else update({ sidebarCollapsed: !preferences.sidebarCollapsed });
    },
    closeMobileNav() {
      setMobileNavOpen(false);
    },
    infoOpen: preferences.infoPanelOpen,
    infoTab: preferences.infoPanelTab,
    setInfoTab(infoPanelTab: InfoPanelTab) {
      update({ infoPanelTab });
    },
    toggleInfo() {
      focusIntent.current = preferences.infoPanelOpen ? "close" : "open";
      update({ infoPanelOpen: !preferences.infoPanelOpen });
    },
    closeInfo() {
      focusIntent.current = "close";
      update({ infoPanelOpen: false });
    },
    infoToggleRef,
    infoCloseRef,
    themeId: preferences.themeId,
    setThemeId(themeId: AdminThemeId) {
      update({ themeId });
    },
    appearanceMode: preferences.appearanceMode,
    setAppearanceMode(appearanceMode: RuntimeAppearanceMode) {
      update({ appearanceMode });
    },
    themeDefinitionId: selectedTheme.id,
    setThemeDefinitionId(themeDefinitionId: string) {
      if (themeCatalogue.online) {
        void themeCatalogue.selectPublished(themeDefinitionId).then(() => update({ themeDefinitionId })).catch(() => undefined);
        return;
      }
      update({ themeDefinitionId });
    },
    typographyScale: preferences.typographyScale,
    setTypographyScale(typographyScale: number) {
      if (!isTypographyScale(typographyScale)) return;
      update({ typographyScale, legacyTypographyId: null, typographyDiagnostic: null });
    },
    tokens,
    saved,
    quickActions,
    appearance,
    activeThemeLabel: selectedTheme.name,
    activeTypographyLabel: typographyLabel(preferences.typographyScale),
    themeCatalogue
  };

  return (
    <ThemeProvider context="admin" mode="applied" appearance={profile}>
      <AdminLayoutProvider value={value}>
        <div
          className={`admin-layout ${mobileNavOpen ? "is-nav-open" : ""}`}
          data-appearance={appearance}
          data-runtime-mode={preferences.appearanceMode}
          data-theme-definition={selectedTheme.id}
          data-typography={String(preferences.typographyScale)}
          style={shellStyle(profile) as CSSProperties}
        >
          <AdminTopBar />
          <div className="admin-workspace">
            {mobileNavOpen ? <button type="button" className="admin-backdrop" aria-label="Dismiss navigation" onClick={() => setMobileNavOpen(false)} /> : null}
            <AdminSidebar />
            <div className="admin-main" data-region="main">
              <div className="content">{children}</div>
            </div>
            <AdminInfoPanel />
          </div>
          <AdminStatusBar />
        </div>
      </AdminLayoutProvider>
    </ThemeProvider>
  );
}
