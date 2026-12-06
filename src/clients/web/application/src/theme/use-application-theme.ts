import { useEffect, useState } from "react";
import { createApplicationThemeClient, readStoredAdminTheme, type ApplicationThemeCode, type TreatmentDocument } from "@eaos/ui/treatment";

export interface ApplicationThemeState {
  readonly status: "idle" | "loading" | "ready" | "missing" | "invalid" | "unavailable";
  readonly document: TreatmentDocument | null;
  readonly message: string | null;
}

export function useApplicationTheme(applicationCode: ApplicationThemeCode | null, saasUrl: string, fetchImpl?: typeof fetch): ApplicationThemeState {
  const [state, setState] = useState<ApplicationThemeState>({ status: applicationCode ? "loading" : "idle", document: null, message: null });

  useEffect(() => {
    if (!applicationCode) {
      setState({ status: "idle", document: null, message: null });
      return;
    }
    const client = createApplicationThemeClient(saasUrl, fetchImpl);
    let cancelled = false;
    setState({ status: "loading", document: null, message: null });

    async function load(quiet: boolean) {
      const result = await client.load(applicationCode as ApplicationThemeCode);
      if (cancelled) return;
      if (result.status === "ready") {
        const document = readStoredAdminTheme(result.theme.document);
        setState(document
          ? { status: "ready", document, message: null }
          : { status: "invalid", document: null, message: "The stored application theme was not usable." });
        return;
      }
      if (result.status === "missing") {
        setState({ status: "missing", document: null, message: null });
        return;
      }
      if (result.status === "invalid") {
        setState({ status: "invalid", document: null, message: "The stored application theme was not usable." });
        return;
      }
      if (!quiet) setState({ status: "unavailable", document: null, message: result.message });
    }

    void load(false);
    const timer = window.setInterval(() => void load(true), 4000);
    const onFocus = () => void load(true);
    window.addEventListener("focus", onFocus);
    return () => {
      cancelled = true;
      window.clearInterval(timer);
      window.removeEventListener("focus", onFocus);
    };
  }, [applicationCode, saasUrl, fetchImpl]);

  return state;
}
