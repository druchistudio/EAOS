import type { AdminShellBranding, AdminShellCrumb } from "@eaos/ui/runtime";
import { clearUserSettingsCache } from "@eaos/ui/runtime";
import { signOutIdentity } from "../entry/discoveryApi";
import { developmentIdentitySubject } from "../engines/api";
import { readActiveUser, readSessionIdentity, signOutLocal } from "../engines/authorization";

const SIGN_OUT_NOTICE = "eaos.session.sign-out-notice";

/**
 * User id for favourites / UserSettings scope. Matches the identity sent on API calls:
 * authenticated session subject when present, otherwise the development identity subject
 * (never "anonymous" in development so UserSetting persistence stays enabled).
 */
export function settingsUserId(): string {
  const active = readActiveUser()?.trim();
  if (active) return active;
  if (import.meta.env.PROD) return "anonymous";
  return developmentIdentitySubject();
}

export function accountDisplayName(): string {
  return readSessionIdentity().userName ?? developmentIdentitySubject();
}

export function accountInitials(name: string): string {
  const parts = name.split(/[\s._-]+/).filter((part) => part.length > 0);
  const source = parts.length > 1 ? parts.slice(0, 2) : [parts[0] ?? name];
  const letters = source.map((part) => part.slice(0, 1).toUpperCase()).join("");
  return letters || "U";
}

export function subscriptionBranding(planName: string | null): AdminShellBranding {
  const title = planName?.trim() || "Unavailable";
  return { mark: title.slice(0, 1).toUpperCase(), title, subtitle: "Subscription" };
}

export function contextCrumbs(homeHref: string, applicationName: string, current?: string | null): AdminShellCrumb[] {
  if (!current) return [{ label: "Home", href: homeHref }, { label: applicationName }];
  return [{ label: "Home", href: homeHref }, { label: applicationName, href: homeHref }, { label: current }];
}

export function pageLabel(value: string): string {
  return value.replace(/[-_]/g, " ").replace(/\b\w/g, (letter) => letter.toUpperCase());
}

export async function signOutApplication(hostUrl: string, fetchImpl: typeof fetch | undefined, navigate: (path: string) => void): Promise<void> {
  try {
    await signOutIdentity(hostUrl, fetchImpl);
    try { sessionStorage.removeItem(SIGN_OUT_NOTICE); } catch { /* session storage can be unavailable */ }
  } catch (reason) {
    const message = reason instanceof Error && reason.message ? reason.message : "Sign out did not complete.";
    try { sessionStorage.setItem(SIGN_OUT_NOTICE, message); } catch { /* session storage can be unavailable */ }
  } finally {
    clearUserSettingsCache();
    signOutLocal();
    navigate("/");
  }
}

export function takeSignOutNotice(): string | null {
  try {
    const message = sessionStorage.getItem(SIGN_OUT_NOTICE);
    if (message) sessionStorage.removeItem(SIGN_OUT_NOTICE);
    return message;
  } catch {
    return null;
  }
}
