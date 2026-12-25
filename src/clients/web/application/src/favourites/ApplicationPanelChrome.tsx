import { useEffect, useMemo, useState, type CSSProperties, type ReactNode } from "react";
import { ThemeProvider, TypographyProvider } from "@eaos/ui";
import {
  APPEARANCE_SETTING_KEYS,
  USER_SETTING_CATEGORIES,
  UserSettingsProvider,
  adminShellStyle,
  readableDarkAppearance,
  useUserSettingsOptional
} from "@eaos/ui/runtime";
import type { AdminLayoutTemplateId } from "@eaos/ui/layout";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { readIdentityAccess } from "../entry/discoveryApi";
import { developmentIdentitySubject, identityHeaders } from "../engines/api";
import { ApplicationFavouritesPanel, type ApplicationPanelIdentity } from "./ApplicationFavouritesPanel";
import { togglePanelPin, updatePanel, type FavouriteScope, type PanelPreferences } from "./store";
import { useFavouriteDocument } from "./use-favourite-document";

const SLIDER_PERSIST_MS = 350;

export interface ApplicationPanelChromeParts {
  readonly panel: ReactNode;
  readonly pinned: boolean;
  readonly onTogglePin: () => void;
  readonly style: CSSProperties;
  readonly markers: Record<string, string>;
  readonly interfaceZoom: number;
}

export function ApplicationPanelChrome({
  scope,
  identity,
  hostUrl,
  fetchImpl,
  layoutTemplateId,
  onLayoutTemplate,
  layoutMessage,
  children
}: {
  scope: FavouriteScope;
  identity: ApplicationPanelIdentity;
  hostUrl: string;
  fetchImpl?: typeof fetch;
  layoutTemplateId?: string;
  onLayoutTemplate?: (templateId: AdminLayoutTemplateId) => void;
  layoutMessage?: string | null;
  children: (chrome: ApplicationPanelChromeParts) => ReactNode;
}) {
  const headers = () => identityHeaders({
    mode: import.meta.env.PROD ? "production" : "development",
    developmentSubject: developmentIdentitySubject(),
    authorization: readIdentityAccess() ?? undefined
  });

  return (
    <UserSettingsProvider
      scope={scope}
      hostUrl={hostUrl}
      headers={headers}
      fetchImpl={fetchImpl}
      enabled={scope.userId !== "anonymous" && Boolean(scope.instanceId) && scope.instanceId !== "unassigned"}
    >
      <ApplicationPanelChromeInner
        scope={scope}
        identity={identity}
        layoutTemplateId={layoutTemplateId}
        onLayoutTemplate={onLayoutTemplate}
        layoutMessage={layoutMessage}
      >
        {children}
      </ApplicationPanelChromeInner>
    </UserSettingsProvider>
  );
}

function ApplicationPanelChromeInner({
  scope,
  identity,
  layoutTemplateId,
  onLayoutTemplate,
  layoutMessage,
  children
}: {
  scope: FavouriteScope;
  identity: ApplicationPanelIdentity;
  layoutTemplateId?: string;
  onLayoutTemplate?: (templateId: AdminLayoutTemplateId) => void;
  layoutMessage?: string | null;
  children: (chrome: ApplicationPanelChromeParts) => ReactNode;
}) {
  const document = useFavouriteDocument(scope);
  const userSettings = useUserSettingsOptional();
  const [prefersDark, setPrefersDark] = useState(systemPrefersDark);
  const [migrated, setMigrated] = useState(false);

  useEffect(() => {
    const media = window.matchMedia?.("(prefers-color-scheme: dark)");
    if (!media) return;
    const onChange = () => setPrefersDark(media.matches);
    media.addEventListener?.("change", onChange);
    return () => media.removeEventListener?.("change", onChange);
  }, []);

  // Migrate browser-local appearance preferences into UserSetting once when the server has none.
  useEffect(() => {
    if (!userSettings || userSettings.loading || migrated) return;
    const hasAppearance = userSettings.getCategory(USER_SETTING_CATEGORIES.appearance).length > 0;
    if (hasAppearance) {
      setMigrated(true);
      return;
    }
    const snapshot = document.panel;
    let cancelled = false;
    void (async () => {
      try {
        await Promise.all([
          userSettings.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.themeMode, snapshot.appearanceMode),
          userSettings.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.theme, snapshot.themeId),
          userSettings.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, snapshot.typographyScale),
          userSettings.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom, snapshot.interfaceZoom)
        ]);
      } catch {
        // Offline or unauthorized — keep browser-local preferences.
      } finally {
        if (!cancelled) setMigrated(true);
      }
    })();
    return () => { cancelled = true; };
    // Capture panel once when hydration finishes — do not re-run on every panel edit.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [userSettings, userSettings?.loading, migrated, scope.userId, scope.instanceId, scope.applicationCode]);

  // Mirror confirmed provider values into the offline favourites document. Skip keys that
  // still have an in-flight or dirty mutation so hydration cannot clobber user edits.
  useEffect(() => {
    if (!userSettings || userSettings.loading) return;
    if (userSettings.getCategory(USER_SETTING_CATEGORIES.appearance).length === 0) return;

    const patch: Partial<PanelPreferences> = {
      ...(!userSettings.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.themeMode)
        && document.panel.appearanceMode !== userSettings.appearanceMode
        ? { appearanceMode: userSettings.appearanceMode }
        : {}),
      ...(!userSettings.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.theme)
        && document.panel.themeId !== userSettings.themeId
        ? { themeId: userSettings.themeId }
        : {}),
      ...(!userSettings.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography)
        && document.panel.typographyScale !== userSettings.typographyScale
        ? { typographyScale: userSettings.typographyScale }
        : {}),
      ...(!userSettings.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom)
        && document.panel.interfaceZoom !== userSettings.interfaceZoom
        ? { interfaceZoom: userSettings.interfaceZoom }
        : {})
    };
    if (Object.keys(patch).length === 0) return;
    try {
      updatePanel(scope, patch);
    } catch {
      /* ignore localStorage write failures */
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps -- panel compared inside; omit to avoid edit loops
  }, [
    userSettings?.loading,
    userSettings?.appearanceMode,
    userSettings?.themeId,
    userSettings?.typographyScale,
    userSettings?.interfaceZoom,
    userSettings?.settings.length,
    scope
  ]);

  const definition = useMemo(() => createDefaultThemeDefinition(), []);

  // Provider is the live source of truth once appearance settings exist (including optimistic
  // edits). Fall back to the favourites panel document only before the first appearance row.
  const hasAppearance = (userSettings?.getCategory(USER_SETTING_CATEGORIES.appearance).length ?? 0) > 0
    || userSettings?.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography) === true
    || userSettings?.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom) === true
    || userSettings?.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.themeMode) === true
    || userSettings?.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.theme) === true;

  const appearanceMode = hasAppearance && userSettings ? userSettings.appearanceMode : document.panel.appearanceMode;
  const typographyScale = hasAppearance && userSettings ? userSettings.typographyScale : document.panel.typographyScale;
  const interfaceZoom = hasAppearance && userSettings ? userSettings.interfaceZoom : document.panel.interfaceZoom;
  const themeId = hasAppearance && userSettings ? userSettings.themeId : document.panel.themeId;
  const appearance = appearanceMode === "system" ? (prefersDark ? "dark" : "light") : appearanceMode;
  const source = definition.appearances[appearance];
  const profile = { ...(appearance === "dark" ? readableDarkAppearance(source) : source), typographyScale };

  async function queueAppearance(patch: Partial<PanelPreferences>): Promise<void> {
    // Keep offline favourites in sync for cold start / disabled provider paths.
    try {
      updatePanel(scope, patch);
    } catch {
      /* ignore */
    }
    if (!userSettings) return;

    const tasks: Promise<void>[] = [];
    if (patch.appearanceMode !== undefined) {
      tasks.push(userSettings.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.themeMode, patch.appearanceMode));
    }
    if (patch.themeId !== undefined) {
      tasks.push(userSettings.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.theme, patch.themeId));
    }
    if (patch.typographyScale !== undefined) {
      tasks.push(userSettings.setSetting(
        USER_SETTING_CATEGORIES.appearance,
        APPEARANCE_SETTING_KEYS.typography,
        patch.typographyScale,
        { persistDelayMs: SLIDER_PERSIST_MS }
      ));
    }
    if (patch.interfaceZoom !== undefined) {
      tasks.push(userSettings.setSetting(
        USER_SETTING_CATEGORIES.appearance,
        APPEARANCE_SETTING_KEYS.interfaceZoom,
        patch.interfaceZoom,
        { persistDelayMs: SLIDER_PERSIST_MS }
      ));
    }
    await Promise.all(tasks);
  }

  return (
    <ThemeProvider context="admin" mode="applied" appearance={profile}>
      <TypographyProvider storageKey={`eaos.typography.${[scope.userId, scope.applicationCode, scope.instanceId].map(encodeURIComponent).join(".")}`}>
      {children({
        panel: (
          <ApplicationFavouritesPanel
            scope={scope}
            identity={identity}
            layoutTemplateId={layoutTemplateId}
            onLayoutTemplate={(templateId) => {
              onLayoutTemplate?.(templateId);
              if (!userSettings) return;
              void userSettings.setSetting(
                USER_SETTING_CATEGORIES.appearance,
                APPEARANCE_SETTING_KEYS.adminLayout,
                templateId
              ).catch(() => { /* tenant publish path already applied; policy may reject override */ });
            }}
            layoutMessage={layoutMessage}
            appearanceMode={appearanceMode}
            themeId={themeId}
            typographyScale={typographyScale}
            interfaceZoom={interfaceZoom}
            appearanceSaving={userSettings?.saving === true}
            appearanceError={userSettings?.error ?? null}
            onAppearanceChange={queueAppearance}
          />
        ),
        pinned: document.pinned,
        onTogglePin: () => {
          try { togglePanelPin(scope); } catch { /* The stored pin is unchanged when the browser rejects the write. */ }
        },
        style: adminShellStyle(profile, appearance),
        markers: {
          "data-appearance": appearance,
          "data-runtime-mode": appearanceMode,
          "data-theme-definition": definition.themeId,
          "data-typography": String(typographyScale),
          "data-interface-zoom": String(interfaceZoom)
        },
        interfaceZoom
      })}
      </TypographyProvider>
    </ThemeProvider>
  );
}

function systemPrefersDark(): boolean {
  return window.matchMedia?.("(prefers-color-scheme: dark)")?.matches === true;
}
