import { useState } from "react";
import { ThemeProvider } from "@eaos/ui";
import { resolveApiBaseUrl } from "@eaos/ui/runtime";
import { ApplicationContextProvider } from "./application-context/ApplicationContext";
import { createBrowserHistory, type HistoryAdapter } from "./router/history";
import { Router } from "./router/Router";
import { Shell } from "./shell/Shell";

export interface AppProps {
  history?: HistoryAdapter;
  fetchImpl?: typeof fetch;
  studioUrl?: string;
  hostUrl?: string;
  saasUrl?: string;
  platform?: "web" | "desktop" | "mobile";
  clientId?: string;
}

export default function App({ history, fetchImpl, studioUrl, hostUrl, saasUrl, platform = "web", clientId }: AppProps) {
  const [stableHistory] = useState(() => history ?? createBrowserHistory());
  const resolvedStudioUrl = studioUrl ?? import.meta.env.VITE_STUDIO_URL ?? "http://localhost:5173";
  const resolvedHostUrl = resolveApiBaseUrl(hostUrl ?? import.meta.env.VITE_EAOS_HOST_URL ?? "", typeof window === "undefined" ? "" : window.location.origin);
  const resolvedSaasUrl = saasUrl ?? import.meta.env.VITE_SAAS_MANAGEMENT_API_URL ?? "http://localhost:5088";

  return (
    <ThemeProvider context="admin" mode="applied">
      <Router history={stableHistory}>
        <ApplicationContextProvider hostUrl={resolvedHostUrl} fetchImpl={fetchImpl}>
          <Shell studioUrl={resolvedStudioUrl} saasUrl={resolvedSaasUrl} hostUrl={resolvedHostUrl} fetchImpl={fetchImpl} platform={platform} clientId={clientId ?? import.meta.env.VITE_EAOS_CLIENT_ID ?? "druchi-commerce-desktop"} />
        </ApplicationContextProvider>
      </Router>
    </ThemeProvider>
  );
}
