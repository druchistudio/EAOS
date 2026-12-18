import React, { type ReactNode } from "react";
import { type ApplicationRegistration, resolveApplicationRuntime } from "./application-runtime";
import { filterNavigation, NavigationMenu } from "./navigation";
import { EmptyNavigationState, UniversalAdminShell, type UniversalAdminShellProps } from "./universal-admin-shell";
import type { AdminShellBranding } from "./admin-shell";

/**
 * Composes the Universal Admin Shell from an application registration.
 * A registration supplies identity, navigation, and workspace content.
 * It does not render a top bar, sidebar, panel, or footer.
 */
export interface ApplicationRuntimeHostProps {
  registration: ApplicationRegistration;
  children: ReactNode;
  currentPath?: string;
  onNavigate?: (path: string) => void;
  navigation?: ReactNode;
  panel?: ReactNode;
  footerItems?: UniversalAdminShellProps["footerItems"];
  breadcrumbs?: UniversalAdminShellProps["breadcrumbs"];
  contextTitle?: UniversalAdminShellProps["contextTitle"];
  contextCrumbs?: UniversalAdminShellProps["contextCrumbs"];
  onContextNavigate?: UniversalAdminShellProps["onContextNavigate"];
  workspace?: UniversalAdminShellProps["workspace"] | null;
  profile?: UniversalAdminShellProps["profile"];
  onSignOut?: () => void;
  onSearch?: () => void;
  onNotifications?: () => void;
  branding?: AdminShellBranding;
  templateId?: string;
  interfaceZoom?: number;
  showPanel?: boolean;
  style?: UniversalAdminShellProps["style"];
  markers?: UniversalAdminShellProps["markers"];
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
  infoToggleRef?: UniversalAdminShellProps["infoToggleRef"];
  infoCloseRef?: UniversalAdminShellProps["infoCloseRef"];
}

export function ApplicationRuntimeHost({
  registration,
  children,
  currentPath,
  onNavigate,
  navigation,
  panel,
  footerItems,
  breadcrumbs,
  contextTitle,
  contextCrumbs,
  onContextNavigate,
  workspace,
  profile,
  onSignOut,
  onSearch,
  onNotifications,
  branding,
  templateId,
  interfaceZoom,
  showPanel,
  style,
  markers,
  collapsed,
  compact,
  navOpen,
  defaultCollapsed,
  onToggleNavigation,
  onDismissNavigation,
  infoOpen,
  infoPinned,
  onToggleInfo,
  onToggleInfoPin,
  onCloseInfo,
  infoToggleRef,
  infoCloseRef
}: ApplicationRuntimeHostProps) {
  const resolved = resolveApplicationRuntime(registration);
  const visible = filterNavigation(resolved.navigation, {
    permissions: registration.permissions,
    entitlements: registration.entitlements
  });
  const menu = navigation ?? (visible.length === 0
    ? <EmptyNavigationState name={resolved.identity.displayName} />
    : (
      <NavigationMenu
        groups={visible}
        accordion={resolved.navigationPresentation === "accordion"}
        currentPath={currentPath}
        onSelect={(item) => {
          if (item.path) onNavigate?.(item.path);
        }}
      />
    ));
  const mark = resolved.identity.mark ?? resolved.identity.displayName.slice(0, 1).toUpperCase();
  return (
    <UniversalAdminShell
      applicationCode={resolved.identity.code}
      displayName={resolved.identity.displayName}
      branding={branding ?? { mark, title: resolved.identity.displayName, subtitle: resolved.identity.code.toUpperCase() }}
      breadcrumbs={breadcrumbs}
      contextTitle={contextTitle}
      contextCrumbs={contextCrumbs}
      onContextNavigate={onContextNavigate}
      workspace={workspace === null ? undefined : workspace ?? { mark, title: resolved.identity.displayName, subtitle: "Development" }}
      profile={profile ?? { initials: mark, name: resolved.identity.displayName, role: "Application" }}
      showPanel={showPanel ?? resolved.panel}
      templateId={templateId ?? resolved.layoutTemplateId}
      interfaceZoom={interfaceZoom}
      navigation={menu}
      panel={panel}
      footerItems={footerItems}
      onSignOut={onSignOut}
      onSearch={onSearch}
      onNotifications={onNotifications}
      style={style}
      collapsed={collapsed}
      compact={compact}
      navOpen={navOpen}
      defaultCollapsed={defaultCollapsed}
      onToggleNavigation={onToggleNavigation}
      onDismissNavigation={onDismissNavigation}
      infoOpen={infoOpen}
      infoPinned={infoPinned}
      onToggleInfo={onToggleInfo}
      onToggleInfoPin={onToggleInfoPin}
      onCloseInfo={onCloseInfo}
      infoToggleRef={infoToggleRef}
      infoCloseRef={infoCloseRef}
      markers={{ ...markers, "data-runtime-host": "eaos-application-runtime" }}
    >
      {children}
    </UniversalAdminShell>
  );
}
