import React, { useEffect, useRef, useState, type CSSProperties, type ReactNode, type RefObject } from "react";
import { paletteColor, resolveThemeColor, type ThemeAppearanceProfile, type ThemeColor } from "@eaos/design-tokens";
import { ADMIN_SHELL_GEOMETRY, layoutTemplateById, shellNavigationPlacement } from "./layout-templates";
import { createDefaultThemeDefinition } from "./treatment";
import { AdminShellPlacementContext } from "./navigation";
import {
  AdminContextBar,
  AdminFooter,
  AdminRightPanel,
  AdminSidebar,
  AdminTopbar,
  AdminWorkspace,
  type AdminFooterItem,
  type AdminShellBranding,
  type AdminShellCrumb,
  type AdminShellProfile,
  type AdminShellWorkspaceOption
} from "./admin-shell";
import "./universal-admin-shell.css";
import { INTERFACE_ZOOM, interfaceZoomStyle, normalizeInterfaceZoom } from "./user-settings/contracts";

export interface UniversalAdminShellProps {
  applicationCode: string;
  displayName: string;
  templateId: string;
  /** Interface zoom percent (50–200, step 5). Independent of typography scale. Default 100. */
  interfaceZoom?: number;
  branding: AdminShellBranding;
  breadcrumbs?: readonly AdminShellCrumb[];
  contextTitle?: string;
  contextCrumbs?: readonly AdminShellCrumb[];
  onContextNavigate?: (href: string) => void;
  workspace?: AdminShellWorkspaceOption;
  searchLabel?: string;
  searchShortcut?: string;
  onSearch?: () => void;
  notificationLabel?: string;
  onNotifications?: () => void;
  profile?: AdminShellProfile;
  helpLabel?: string;
  onHelp?: () => void;
  onSignOut?: () => void;
  navigation: ReactNode;
  panel?: ReactNode;
  panelTitle?: string;
  showPanel?: boolean;
  footerItems?: readonly AdminFooterItem[];
  className?: string;
  style?: CSSProperties;
  markers?: Record<string, string>;
  collapsed?: boolean;
  compact?: boolean;
  navOpen?: boolean;
  defaultCollapsed?: boolean;
  onToggleNavigation?: () => void;
  onDismissNavigation?: () => void;
  infoOpen?: boolean;
  infoPinned?: boolean;
  onToggleInfo?: () => void;
  onToggleInfoPin?: () => void;
  onCloseInfo?: () => void;
  infoToggleRef?: RefObject<HTMLButtonElement | null>;
  infoCloseRef?: RefObject<HTMLButtonElement | null>;
  children: ReactNode;
}

/**
 * The one EAOS Admin Shell.
 * Applications supply identity, navigation, and workspace content.
 */
export function UniversalAdminShell({
  applicationCode,
  displayName,
  templateId,
  interfaceZoom = INTERFACE_ZOOM.defaultValue,
  branding,
  breadcrumbs,
  contextTitle,
  contextCrumbs = [],
  onContextNavigate,
  workspace,
  searchLabel,
  searchShortcut,
  onSearch,
  notificationLabel,
  onNotifications,
  profile,
  helpLabel,
  onHelp,
  onSignOut,
  navigation,
  panel,
  panelTitle,
  showPanel = true,
  footerItems,
  className,
  style,
  markers,
  collapsed: collapsedProp,
  compact: compactProp,
  navOpen: navOpenProp,
  defaultCollapsed = false,
  onToggleNavigation,
  onDismissNavigation,
  infoOpen: infoOpenProp,
  infoPinned = false,
  onToggleInfo,
  onToggleInfoPin,
  onCloseInfo,
  infoToggleRef,
  infoCloseRef,
  children
}: UniversalAdminShellProps) {
  const [internalCompact, setInternalCompact] = useState(() => typeof window.matchMedia === "function" && window.matchMedia("(max-width: 900px)").matches);
  const [internalCollapsed, setInternalCollapsed] = useState(defaultCollapsed || layoutTemplateById(templateId).sidebar.defaultCollapsed);
  const [internalNavOpen, setInternalNavOpen] = useState(false);
  const [internalInfoOpen, setInternalInfoOpen] = useState(infoPinned);
  const sidebarRef = useRef<HTMLElement>(null);
  const [contextInset, setContextInset] = useState(ADMIN_SHELL_GEOMETRY.sidebarExpanded + 4);
  const compact = compactProp ?? internalCompact;
  const navOpen = navOpenProp ?? internalNavOpen;
  const infoOpen = infoOpenProp ?? internalInfoOpen;

  useEffect(() => {
    if (compactProp !== undefined || typeof window.matchMedia !== "function") return;
    const media = window.matchMedia("(max-width: 900px)");
    const onChange = () => {
      setInternalCompact(media.matches);
      if (!media.matches) setInternalNavOpen(false);
    };
    onChange();
    media.addEventListener?.("change", onChange);
    return () => media.removeEventListener?.("change", onChange);
  }, [compactProp]);

  useEffect(() => {
    if (collapsedProp !== undefined) return;
    setInternalCollapsed(defaultCollapsed || layoutTemplateById(templateId).sidebar.defaultCollapsed);
  }, [collapsedProp, defaultCollapsed, templateId]);

  function toggleNavigation() {
    if (onToggleNavigation) {
      onToggleNavigation();
      return;
    }
    if (compact) setInternalNavOpen((open) => !open);
    else setInternalCollapsed((current) => !current);
  }

  function dismissNavigation() {
    if (onDismissNavigation) {
      onDismissNavigation();
      return;
    }
    setInternalNavOpen(false);
  }

  function toggleInfo() {
    if (onToggleInfo) {
      onToggleInfo();
      return;
    }
    setInternalInfoOpen((open) => !open);
  }

  function closeInfo() {
    if (onCloseInfo) {
      onCloseInfo();
      return;
    }
    setInternalInfoOpen(false);
  }

  const placement = shellNavigationPlacement(templateId);
  const userCollapsed = collapsedProp ?? internalCollapsed;
  const collapsed = placement === "horizontal" ? false : userCollapsed;
  const menuPlacement = placement === "rail" && collapsed && !compact ? "rail" : placement === "horizontal" ? "horizontal" : "sidebar";
  const showLabels = placement === "horizontal" || !(collapsed && !compact);
  const crumbs = breadcrumbs ?? [{ label: "EAOS" }, { label: displayName }];
  const zoomPercent = normalizeInterfaceZoom(interfaceZoom);
  const zoomStyle = interfaceZoomStyle(zoomPercent);

  useEffect(() => {
    const node = sidebarRef.current;
    if (!node) return;
    const measure = () => setContextInset(sidebarContextInset(node, collapsed, compact));
    measure();
    const observer = typeof ResizeObserver === "undefined" ? null : new ResizeObserver(measure);
    observer?.observe(node);
    window.addEventListener("resize", measure);
    return () => {
      observer?.disconnect();
      window.removeEventListener("resize", measure);
    };
  }, [collapsed, compact, showLabels]);

  useEffect(() => {
    // Publish zoom for portal-hosted overlays without changing browser zoom or devicePixelRatio.
    const root = document.documentElement;
    root.style.setProperty("--eaos-interface-zoom", String(zoomPercent / 100));
    root.setAttribute("data-eaos-interface-zoom", String(zoomPercent));
    return () => {
      if (root.getAttribute("data-eaos-interface-zoom") === String(zoomPercent)) {
        root.style.removeProperty("--eaos-interface-zoom");
        root.removeAttribute("data-eaos-interface-zoom");
      }
    };
  }, [zoomPercent]);

  const footer = footerItems ?? [
    { id: "application", section: "left" as const, label: displayName },
    { id: "environment", section: "middle" as const, label: "Development" },
    { id: "platform", section: "right" as const, label: "EAOS" }
  ];

  return (
    <AdminShellPlacementContext.Provider value={menuPlacement}>
    <div
      className={`eaos-admin-shell admin-layout${className ? ` ${className}` : ""}${navOpen ? " is-nav-open" : ""}`}
      data-shell="eaos-universal-admin"
      data-runtime="eaos-application"
      data-application={applicationCode}
      data-layout-template={templateId}
      data-navigation-placement={placement}
      data-interface-zoom={String(zoomPercent)}
      data-region="shell"
      {...markers}
      style={{
        ["--admin-topbar-height" as string]: `${ADMIN_SHELL_GEOMETRY.topbarHeight}px`,
        ["--admin-sidebar-width" as string]: `${ADMIN_SHELL_GEOMETRY.sidebarExpanded}px`,
        ["--admin-sidebar-collapsed" as string]: `${ADMIN_SHELL_GEOMETRY.sidebarCollapsed}px`,
        ["--admin-footer-height" as string]: `${ADMIN_SHELL_GEOMETRY.footerHeight}px`,
        ["--admin-content-padding" as string]: `${ADMIN_SHELL_GEOMETRY.contentPadding}px`,
        ["--admin-panel-width" as string]: `${ADMIN_SHELL_GEOMETRY.rightPanelReference}px`,
        ["--admin-context-inset" as string]: `${contextInset}px`,
        ...zoomStyle,
        ...panelHeaderStyle(markers?.["data-appearance"] === "dark" ? "dark" : "light"),
        ...style
      }}
    >
      <AdminTopbar
        breadcrumbs={crumbs}
        searchLabel={searchLabel}
        searchShortcut={searchShortcut}
        onSearch={onSearch}
        notificationLabel={notificationLabel}
        onNotifications={onNotifications}
        showPanel={showPanel}
        infoOpen={infoOpen}
        onToggleInfo={toggleInfo}
        infoToggleRef={infoToggleRef}
        collapsed={collapsed}
        compact={compact}
        navOpen={navOpen}
        onToggleNavigation={toggleNavigation}
        onHelp={onHelp}
        onSignOut={onSignOut}
        profile={profile}
        contextTitle={contextTitle}
        contextCrumbs={contextCrumbs}
        onContextNavigate={onContextNavigate}
      />
      {contextTitle ? <AdminContextBar title={contextTitle} crumbs={contextCrumbs} onNavigate={onContextNavigate} /> : null}
      <div className="admin-workspace" data-region="workspace" data-application-name={displayName}>
        {compact && navOpen ? <button type="button" className="admin-backdrop" aria-label="Dismiss navigation" onClick={dismissNavigation} /> : null}
        <AdminSidebar
          rootRef={sidebarRef}
          branding={branding}
          workspace={workspace}
          collapsed={collapsed}
          showLabels={showLabels}
          navigation={navigation}
          helpLabel={helpLabel}
          onHelp={onHelp}
          profile={profile}
        />
        <div className="admin-main" data-region="main" style={{ flex: "1 1 auto", minWidth: 0, maxWidth: "none" }}>
          <AdminWorkspace>{children}</AdminWorkspace>
        </div>
        {showPanel ? (
          <AdminRightPanel open={infoOpen} pinned={infoPinned} onTogglePin={onToggleInfoPin} title={panelTitle} onClose={closeInfo} closeRef={infoCloseRef}>
            {panel ?? <div className="info-panel-body"><p data-typography-role="empty-state-description">No details are published for {displayName}.</p></div>}
          </AdminRightPanel>
        ) : null}
      </div>
      <AdminFooter items={footer} />
    </div>
    </AdminShellPlacementContext.Provider>
  );
}

const defaultHeaderProfile = createDefaultThemeDefinition().appearances.light;

function panelHeaderStyle(appearance: "light" | "dark"): CSSProperties {
  const header = adminShellStyle(defaultHeaderProfile, appearance);
  return {
    ["--shell-panel-header-bg" as string]: header["--shell-panel-header-bg"],
    ["--shell-panel-header-fg" as string]: header["--shell-panel-header-fg"]
  };
}

/** Shell colors from the active theme profile. Callers pass this as the shell style. */
export function adminShellStyle(profile: ThemeAppearanceProfile, appearance: "light" | "dark"): Record<string, string> {
  const paint = (color: ThemeColor) => resolveThemeColor(profile, color) ?? "transparent";
  const headerBackground = appearance === "dark" ? "50" : "900";
  const headerForeground = appearance === "dark" ? "900" : "50";
  return {
    "--color-foreground": paint(profile.semantic.foreground),
    "--color-muted-foreground": paint(profile.semantic.mutedForeground),
    "--color-border": paint(profile.semantic.border),
    "--shell-topbar-bg": paint(profile.navigation.topBar.background),
    "--shell-topbar-fg": paint(profile.navigation.topBar.foreground),
    "--shell-topbar-border": paint(profile.navigation.topBar.border),
    "--shell-sidebar-bg": paint(profile.navigation.sidebar.background),
    "--shell-sidebar-fg": paint(profile.navigation.sidebar.foreground),
    "--shell-sidebar-muted": paint(profile.navigation.sidebar.mutedText),
    "--shell-sidebar-selected-bg": paint(profile.navigation.sidebar.selectedBackground),
    "--shell-sidebar-selected-fg": paint(profile.navigation.sidebar.selectedForeground),
    "--shell-panel-bg": paint(profile.navigation.rightPanel.background),
    "--shell-panel-fg": paint(profile.navigation.rightPanel.foreground),
    "--shell-panel-border": paint(profile.navigation.rightPanel.border),
    "--shell-panel-header-bg": paint(paletteColor("secondary", headerBackground)),
    "--shell-panel-header-fg": paint(paletteColor("secondary", headerForeground)),
    "--shell-tab-bg": paint(profile.navigation.rightPanelTabBar.background),
    "--shell-tab-fg": paint(profile.navigation.rightPanelTabBar.unselectedForeground),
    "--shell-tab-selected-bg": paint(profile.navigation.rightPanelSelectedTab.background),
    "--shell-tab-selected-fg": paint(profile.navigation.rightPanelSelectedTab.foreground),
    "--shell-footer-bg": paint(profile.navigation.footer.background),
    "--shell-footer-fg": paint(profile.navigation.footer.foreground),
    "--shell-footer-border": paint(profile.navigation.footer.border)
  };
}

function sidebarContextInset(node: HTMLElement, collapsed: boolean, compact: boolean): number {
  const position = getComputedStyle(node).position;
  if (compact || position === "absolute" || position === "fixed") return 4;
  const width = node.getBoundingClientRect().width;
  const sidebar = width > 0 ? Math.round(width) : collapsed ? ADMIN_SHELL_GEOMETRY.sidebarCollapsed : ADMIN_SHELL_GEOMETRY.sidebarExpanded;
  return sidebar + 4;
}

export function EmptyNavigationState({ name }: { name: string }) {
  return <p className="eaos-empty-navigation" data-typography-role="empty-state-description" role="status">No navigation is published for {name}.</p>;
}
