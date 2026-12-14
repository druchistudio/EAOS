import { useEffect, useState, type ReactNode } from "react";
import { isRequestCancelled } from "@eaos/api-client";
import { ThemeProvider } from "@eaos/ui";
import { readAdminLayoutPreferences } from "../layout/admin-preferences";
import { resolveRuntimeProfile, runtimeThemeById, systemPrefersDark, withRuntimeTypographyScale } from "../layout/runtime-theme";
import { studioHostConfig } from "./eaosHostConfig";
import { createCatalogueModelApi } from "./catalogueModelApi";
import { authoringErrorLines, type CataloguePlugin, type DefineEntityInput } from "./platformAuthoringApi";
import { StudioAuthoringWorkspace } from "./StudioAuthoringWorkspace";
import { readAuthorityFromUrl } from "@eaos/entity-workspace";

export function StudioAuthoringWorkspaceRoute() {
  readAuthorityFromUrl(window.location.search);
  const host = studioHostConfig();
  const [plugins, setPlugins] = useState<CataloguePlugin[]>([]);
  const [diagnostics, setDiagnostics] = useState<Array<{ code: string; path: string; message: string }>>([]);
  const [busy, setBusy] = useState(false);
  const [loadError, setLoadError] = useState("");

  useEffect(() => {
    if (!host.baseUrl) return;
    const controller = new AbortController();
    createCatalogueModelApi(host.baseUrl).listPlugins(controller.signal)
      .then(response => {
        if (controller.signal.aborted) return;
        setLoadError("");
        setPlugins(response.body.items ?? []);
      })
      .catch(error => {
        if (controller.signal.aborted || isRequestCancelled(error)) return;
        setLoadError(authoringErrorLines(error)[0]?.message ?? "The plugin catalogue could not be loaded.");
      });
    return () => controller.abort();
  }, [host.baseUrl]);

  if (!host.baseUrl)
    return <p role="alert">Set VITE_EAOS_HOST_URL to the EAOS.Host address before opening the entity workspace.</p>;
  if (loadError)
    return <p role="alert">{loadError}</p>;

  return (
    <AuthoringTheme>
      <StudioAuthoringWorkspace
        plugins={plugins}
        busy={busy}
        diagnostics={diagnostics}
        onList={(pluginId) => createCatalogueModelApi(host.baseUrl).listModels(pluginId).then(response => response.body.items)}
        onSave={async (pluginId, input) => saveAuthoringEntity(host.baseUrl, pluginId, input, setBusy, setDiagnostics)}
      />
    </AuthoringTheme>
  );
}

function AuthoringTheme({ children }: { children: ReactNode }) {
  const preferences = readAdminLayoutPreferences();
  const profile = withRuntimeTypographyScale(
    resolveRuntimeProfile(runtimeThemeById(preferences.themeDefinitionId).theme, preferences.appearanceMode, systemPrefersDark()),
    preferences.typographyScale
  );
  return (
    <ThemeProvider context="admin" mode="applied" appearance={profile}>
      {children}
    </ThemeProvider>
  );
}

async function saveAuthoringEntity(
  baseUrl: string,
  pluginId: string,
  input: DefineEntityInput,
  setBusy: (busy: boolean) => void,
  setDiagnostics: (items: Array<{ code: string; path: string; message: string }>) => void
): Promise<boolean> {
  setBusy(true);
  setDiagnostics([]);
  try {
    await createCatalogueModelApi(baseUrl).saveModel(pluginId, input);
    return true;
  } catch (error) {
    setDiagnostics(authoringErrorLines(error));
    return false;
  } finally {
    setBusy(false);
  }
}
