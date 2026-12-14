import { createContext, useContext, type ReactNode, type RefObject } from "react";
import type { AdminLayoutTemplateId } from "@eaos/ui/layout";
import type { AdminThemeId, InfoPanelTab, QuickAction, StudioThemeTokens } from "./admin-preferences";
import type { RuntimeAppearanceMode } from "./runtime-theme";
import type { AdminThemeCatalogue } from "../theme-builder/theme-catalogue-state";

export interface AdminNavItem {
  id: string;
  label: string;
  icon: ReactNode;
}

export interface AdminNavGroup {
  label: string;
  items: readonly AdminNavItem[];
}

export interface AdminLayoutContextValue {
  section: string;
  groups: readonly AdminNavGroup[];
  onNavigate: (sectionId: string) => void;
  collapsed: boolean;
  mobileNavOpen: boolean;
  compact: boolean;
  toggleNavigation: () => void;
  closeMobileNav: () => void;
  infoOpen: boolean;
  infoPinned: boolean;
  toggleInfoPin: () => void;
  infoTab: InfoPanelTab;
  setInfoTab: (tab: InfoPanelTab) => void;
  toggleInfo: () => void;
  closeInfo: () => void;
  infoToggleRef: RefObject<HTMLButtonElement | null>;
  infoCloseRef: RefObject<HTMLButtonElement | null>;
  themeId: AdminThemeId;
  setThemeId: (themeId: AdminThemeId) => void;
  appearanceMode: RuntimeAppearanceMode;
  setAppearanceMode: (mode: RuntimeAppearanceMode) => void;
  themeDefinitionId: string;
  setThemeDefinitionId: (id: string) => void;
  typographyScale: number;
  setTypographyScale: (typographyScale: number) => void;
  layoutTemplateId: AdminLayoutTemplateId;
  publishedTemplateId: AdminLayoutTemplateId;
  setLayoutTemplateId: (layoutTemplateId: AdminLayoutTemplateId) => void;
  revertLayoutTemplate: () => void;
  publishLayoutTemplate: (layoutTemplateId: AdminLayoutTemplateId) => Promise<void>;
  layoutTemplateMessage: string | null;
  tokens: StudioThemeTokens;
  saved: boolean;
  quickActions: readonly QuickAction[];
  appearance: "light" | "dark";
  activeThemeLabel: string;
  activeTypographyLabel: string;
  themeCatalogue: AdminThemeCatalogue;
}

const AdminLayoutContext = createContext<AdminLayoutContextValue | null>(null);

export function useOptionalAdminLayout(): AdminLayoutContextValue | null {
  return useContext(AdminLayoutContext);
}

export function AdminLayoutProvider({
  value,
  children
}: {
  value: AdminLayoutContextValue;
  children: ReactNode;
}) {
  return <AdminLayoutContext.Provider value={value}>{children}</AdminLayoutContext.Provider>;
}

export function useAdminLayout(): AdminLayoutContextValue {
  const value = useContext(AdminLayoutContext);
  if (value === null) throw new Error("Admin layout context is missing.");
  return value;
}
