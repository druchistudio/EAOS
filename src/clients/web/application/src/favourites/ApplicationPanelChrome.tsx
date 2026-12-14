import { useEffect, useMemo, useState, type CSSProperties, type ReactNode } from "react";
import { ThemeProvider } from "@eaos/ui";
import { adminShellStyle, readableDarkAppearance } from "@eaos/ui/runtime";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import type { AdminLayoutTemplateId } from "@eaos/ui/layout";
import { ApplicationFavouritesPanel, type ApplicationPanelIdentity } from "./ApplicationFavouritesPanel";
import { togglePanelPin, type FavouriteScope } from "./store";
import { useFavouriteDocument } from "./use-favourite-document";

export interface ApplicationPanelChromeParts {
  readonly panel: ReactNode;
  readonly pinned: boolean;
  readonly onTogglePin: () => void;
  readonly style: CSSProperties;
  readonly markers: Record<string, string>;
}

export function ApplicationPanelChrome({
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
  const [prefersDark, setPrefersDark] = useState(systemPrefersDark);

  useEffect(() => {
    const media = window.matchMedia?.("(prefers-color-scheme: dark)");
    if (!media) return;
    const onChange = () => setPrefersDark(media.matches);
    media.addEventListener?.("change", onChange);
    return () => media.removeEventListener?.("change", onChange);
  }, []);

  const definition = useMemo(() => createDefaultThemeDefinition(), []);
  const appearance = document.panel.appearanceMode === "system" ? (prefersDark ? "dark" : "light") : document.panel.appearanceMode;
  const source = definition.appearances[appearance];
  const profile = { ...(appearance === "dark" ? readableDarkAppearance(source) : source), typographyScale: document.panel.typographyScale };

  return (
    <ThemeProvider context="admin" mode="applied" appearance={profile}>
      {children({
        panel: (
          <ApplicationFavouritesPanel
            scope={scope}
            identity={identity}
            layoutTemplateId={layoutTemplateId}
            onLayoutTemplate={onLayoutTemplate}
            layoutMessage={layoutMessage}
          />
        ),
        pinned: document.pinned,
        onTogglePin: () => {
          try { togglePanelPin(scope); } catch { /* The stored pin is unchanged when the browser rejects the write. */ }
        },
        style: adminShellStyle(profile, appearance),
        markers: {
          "data-appearance": appearance,
          "data-runtime-mode": document.panel.appearanceMode,
          "data-theme-definition": definition.themeId,
          "data-typography": String(document.panel.typographyScale)
        }
      })}
    </ThemeProvider>
  );
}

function systemPrefersDark(): boolean {
  return window.matchMedia?.("(prefers-color-scheme: dark)")?.matches === true;
}
