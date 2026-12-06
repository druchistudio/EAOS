export const selectedApplicationStorageKey = "eaos.studio.platformAuthoring.selectedApplicationId";

export type HostConfigProblem = "missing" | "invalid";

export interface EaosHostConfig {
  baseUrl: string;
  problem?: HostConfigProblem;
}

export function resolveEaosHostConfig(explicit: string | undefined, launchUrl: string | undefined): EaosHostConfig {
  const candidate = explicit?.trim() || launchUrl?.trim() || "";
  if (!candidate)
    return { baseUrl: "", problem: "missing" };

  let parsed: URL;
  try {
    parsed = new URL(candidate);
  } catch {
    return { baseUrl: "", problem: "invalid" };
  }

  if ((parsed.protocol !== "http:" && parsed.protocol !== "https:") || parsed.host.length === 0)
    return { baseUrl: "", problem: "invalid" };

  return { baseUrl: candidate.replace(/\/$/, "") };
}

export function studioHostConfig(): EaosHostConfig {
  return resolveEaosHostConfig(import.meta.env.VITE_EAOS_HOST_URL, __EAOS_HOST_LAUNCH_URL__);
}

export function hostConfigurationMessage(problem: HostConfigProblem): string {
  if (problem === "invalid")
    return "VITE_EAOS_HOST_URL is not a valid http(s) address. Set it to the EAOS.Host address from the host launch profile.";
  return "Set VITE_EAOS_HOST_URL to the EAOS.Host address. When it is unset, Studio development uses the applicationUrl in EAOS.Host Properties/launchSettings.json.";
}

export function readSelectedApplicationId(storage: Storage | undefined): string {
  try {
    return storage?.getItem(selectedApplicationStorageKey)?.trim() ?? "";
  } catch {
    return "";
  }
}

export function writeSelectedApplicationId(storage: Storage | undefined, applicationId: string): void {
  try {
    storage?.setItem(selectedApplicationStorageKey, applicationId);
  } catch {
    // The selected id is transient UI state. The draft itself stays on EAOS.Host.
  }
}

export function clearSelectedApplicationId(storage: Storage | undefined): void {
  try {
    storage?.removeItem(selectedApplicationStorageKey);
  } catch {
    // Ignore storage failures. They do not change the host draft.
  }
}
