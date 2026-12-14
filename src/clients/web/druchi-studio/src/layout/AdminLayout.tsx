import { useEffect, useRef, useState, useSyncExternalStore, type CSSProperties, type ReactNode } from "react";
import { isTypographyScale } from "@eaos/design-tokens";
import { createLayoutTemplateClient, layoutTemplateById, layoutTemplateScopeId, shellNavigationPlacement, type AdminLayoutTemplateId, type StoredLayoutTemplate } from "@eaos/ui/layout";
import { NavigationMenu, type NavigationItem } from "@eaos/ui/navigation";
import { ThemeProvider } from "@eaos/ui";
import { ApplicationRuntimeHost, registrationByCode } from "@eaos/ui/runtime";
import { AdminInfoPanel } from "./AdminInfoPanel";
import {
  getRegisteredStatusItems,
  readAdminLayoutPreferences,
  STUDIO_RELEASE,
  subscribeStatusItems,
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
import { AdminLayoutProvider, useAdminLayout, type AdminNavGroup } from "./admin-layout-context";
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
  onSignOut,
  children
}: {
  section: string;
  groups: readonly AdminNavGroup[];
  onNavigate: (sectionId: string) => void;
  tokens: StudioThemeTokens;
  saved: boolean;
  quickActions: readonly QuickAction[];
  onSignOut?: () => void;
  children: ReactNode;
}) {
  const [preferences, setPreferences] = useState<AdminLayoutPreferences>(readAdminLayoutPreferences);
  const [draftTemplateId, setDraftTemplateId] = useState<AdminLayoutTemplateId | null>(null);
  const [layoutTemplateMessage, setLayoutTemplateMessage] = useState<string | null>(null);
  const storedTemplate = useRef<StoredLayoutTemplate | null>(null);
  const templateRequest = useRef(0);
  const draftTouched = useRef(false);
  const activeTemplateId = draftTemplateId ?? preferences.layoutTemplateId;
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
    const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL;
    const scopeId = layoutTemplateScopeId(import.meta.env.VITE_EAOS_ENTRY === "smp" ? "smp" : "studio");
    if (!baseUrl?.trim() || !scopeId) return;
    const token = ++templateRequest.current;
    const client = createLayoutTemplateClient(baseUrl);
    let cancelled = false;
    void client.load(scopeId).then((result) => {
      if (cancelled || token !== templateRequest.current) return;
      if (result.status === "ready") {
        storedTemplate.current = result.stored;
        const template = layoutTemplateById(result.stored.templateId);
        if (!draftTouched.current) setDraftTemplateId(null);
        setPreferences((current) => ({ ...current, layoutTemplateId: template.id }));
        setLayoutTemplateMessage(null);
        return;
      }
      if (result.status === "unavailable") {
        setLayoutTemplateMessage(result.message);
        return;
      }
      storedTemplate.current = null;
      if (!draftTouched.current) setDraftTemplateId(null);
      setPreferences((current) => ({ ...current, layoutTemplateId: "classic-sidebar" }));
      setLayoutTemplateMessage(result.status === "invalid" ? "The stored layout template was not usable." : null);
    });
    return () => {
      cancelled = true;
    };
  }, []);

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
    infoPinned: preferences.infoPanelPinned,
    toggleInfoPin() {
      update({ infoPanelPinned: !preferences.infoPanelPinned });
    },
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
    layoutTemplateId: activeTemplateId,
    publishedTemplateId: preferences.layoutTemplateId,
    layoutTemplateMessage,
    setLayoutTemplateId(layoutTemplateId: AdminLayoutTemplateId) {
      const template = layoutTemplateById(layoutTemplateId);
      draftTouched.current = true;
      setDraftTemplateId(template.id);
      setLayoutTemplateMessage(null);
    },
    revertLayoutTemplate() {
      draftTouched.current = false;
      setDraftTemplateId(null);
      setLayoutTemplateMessage(null);
    },
    async publishLayoutTemplate(layoutTemplateId: AdminLayoutTemplateId) {
      const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL;
      const scopeId = layoutTemplateScopeId(import.meta.env.VITE_EAOS_ENTRY === "smp" ? "smp" : "studio");
      const template = layoutTemplateById(layoutTemplateId);
      if (!baseUrl?.trim() || !scopeId) {
        setLayoutTemplateMessage("Layout publishing needs the SaaS Management API.");
        return;
      }
      const token = ++templateRequest.current;
      try {
        const saved = await createLayoutTemplateClient(baseUrl).save(scopeId, template.id, storedTemplate.current);
        if (token !== templateRequest.current) return;
        storedTemplate.current = saved;
        draftTouched.current = false;
        setDraftTemplateId(null);
        update({ layoutTemplateId: template.id });
        setLayoutTemplateMessage(null);
      } catch {
        setLayoutTemplateMessage("The layout template was not published.");
      }
    },
    tokens,
    saved,
    quickActions,
    appearance,
    activeThemeLabel: selectedTheme.name,
    activeTypographyLabel: typographyLabel(preferences.typographyScale),
    themeCatalogue
  };

  const smp = import.meta.env.VITE_EAOS_ENTRY === "smp";
  return (
    <ThemeProvider context="admin" mode="applied" appearance={profile}>
      <AdminLayoutProvider value={value}>
        <StudioShell
          smp={smp}
          onSignOut={onSignOut}
          style={shellStyle(profile, appearance) as CSSProperties}
          markers={{
            "data-appearance": appearance,
            "data-runtime-mode": preferences.appearanceMode,
            "data-theme-definition": selectedTheme.id,
            "data-typography": String(preferences.typographyScale)
          }}
        >
          {children}
        </StudioShell>
      </AdminLayoutProvider>
    </ThemeProvider>
  );
}

function StudioShell({
  smp,
  onSignOut,
  style,
  markers,
  children
}: {
  smp: boolean;
  onSignOut?: () => void;
  style: CSSProperties;
  markers: Record<string, string>;
  children: ReactNode;
}) {
  const layout = useAdminLayout();
  const registered = useSyncExternalStore(subscribeStatusItems, getRegisteredStatusItems, getRegisteredStatusItems);
  const placement = shellNavigationPlacement(layout.layoutTemplateId);
  const [railExpanded, setRailExpanded] = useState(false);
  useEffect(() => { setRailExpanded(false); }, [layout.layoutTemplateId]);
  const collapsed = placement === "rail" ? !railExpanded : layout.collapsed;
  const iconRail = (placement === "rail" && !railExpanded && !layout.compact) || (placement === "sidebar" && layout.collapsed && !layout.compact);
  return (
    <ApplicationRuntimeHost
      registration={registrationByCode(smp ? "smp" : "studio")}
      templateId={layout.layoutTemplateId}
      style={style}
      markers={markers}
      branding={{ mark: smp ? "S" : "D", title: smp ? "EAOS" : "DruChi", subtitle: smp ? "SMP" : "STUDIO" }}
      breadcrumbs={[{ label: "EAOS" }, { label: layout.section }]}
      workspace={{ mark: "E", title: "EAOS Workspace", subtitle: "Development" }}
      profile={{ initials: "EA", name: "EAOS Admin", role: "Workspace owner" }}
      onSignOut={onSignOut}
      collapsed={collapsed}
      compact={layout.compact}
      navOpen={layout.mobileNavOpen}
      onToggleNavigation={() => {
        if (placement === "rail" && !layout.compact) setRailExpanded((current) => !current);
        else layout.toggleNavigation();
      }}
      onDismissNavigation={layout.closeMobileNav}
      infoOpen={layout.infoOpen}
      infoPinned={layout.infoPinned}
      onToggleInfo={layout.toggleInfo}
      onToggleInfoPin={layout.toggleInfoPin}
      onCloseInfo={layout.closeInfo}
      infoToggleRef={layout.infoToggleRef}
      infoCloseRef={layout.infoCloseRef}
      navigation={
        <NavigationMenu
          accordion
          showLabels={!iconRail}
          forceExpanded={iconRail}
          orientation={placement === "horizontal" ? "horizontal" : "vertical"}
          activeId={layout.section}
          groups={layout.groups.map((group) => ({
            id: group.label,
            label: group.label,
            items: group.items.map((item) => ({ id: item.id, label: item.label, icon: item.icon }))
          }))}
          onSelect={(item: NavigationItem) => {
            layout.onNavigate(item.id);
            layout.closeMobileNav();
          }}
        />
      }
      panel={<AdminInfoPanel />}
      footerItems={[
        { id: "workspace", section: "left", label: smp ? "EAOS SMP" : "DruChi Studio" },
        { id: "page", section: "left", label: layout.section },
        { id: "environment", section: "middle", label: "Development" },
        { id: "persistence", section: "right", label: layout.saved ? "Saved in this browser" : "Theme tokens are stored in this browser" },
        { id: "version", section: "right", label: `v${STUDIO_RELEASE}` },
        ...registered
      ]}
    >
      {children}
    </ApplicationRuntimeHost>
  );
}
