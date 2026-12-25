import { useState } from "react";
import { LoginKit, type LoginClient, type LoginResult } from "@eaos/identity-ui-kit";
import { hostConfigurationMessage, studioHostConfig } from "../platform/eaosHostConfig";

const accessKey = "eaos.smp.identity.access";
const restrictedKey = "eaos.smp.identity.restricted";
const userIdKey = "eaos.smp.identity.user-id";

export function smpIdentityAuthenticated(): boolean {
  try {
    return sessionStorage.getItem(accessKey) !== null;
  } catch {
    return false;
  }
}

/** The signed-in operator's access token, sent as a bearer token. The server verifies it. It is never trusted as a claim in the browser. */
export function smpAccessToken(): string | null {
  try {
    return sessionStorage.getItem(accessKey);
  } catch {
    return null;
  }
}

export function smpUserId(): string | null {
  try { return sessionStorage.getItem(userIdKey)?.trim() || null; } catch { return null; }
}

export function clearSmpSession(): void {
  sessionStorage.removeItem(accessKey);
  sessionStorage.removeItem(restrictedKey);
  sessionStorage.removeItem(userIdKey);
}

export async function restoreSmpSession(baseUrl: string): Promise<"authenticated" | "password-change-required" | "signed-out"> {
  const access = sessionStorage.getItem(accessKey);
  const restricted = sessionStorage.getItem(restrictedKey);
  if (!access && restricted) return "password-change-required";
  if (!access) return "signed-out";
  try {
    const response = await fetch(`${baseUrl}/api/v1/platform/identity/smp/session`, { headers: { Accept: "application/json", Authorization: `Bearer ${access}` } });
    if (response.ok) {
      const body = await response.json().catch(() => null) as { userId?: unknown } | null;
      if (typeof body?.userId === "string" && body.userId.trim()) sessionStorage.setItem(userIdKey, body.userId.trim());
      else sessionStorage.removeItem(userIdKey);
      return "authenticated";
    }
    sessionStorage.removeItem(userIdKey);
    sessionStorage.removeItem(accessKey);
    return restricted ? "password-change-required" : "signed-out";
  } catch {
    sessionStorage.removeItem(userIdKey);
    sessionStorage.removeItem(accessKey);
    return "signed-out";
  }
}

export async function signOutSmp(baseUrl: string): Promise<void> {
  const token = sessionStorage.getItem(accessKey) ?? sessionStorage.getItem(restrictedKey) ?? "";
  try {
    if (token) await post(baseUrl, "/api/v1/platform/identity/smp/logout", {}, token);
  } catch {
    // An expired session is already unusable. Local sign-out still completes.
  }
  clearSmpSession();
}

export function SmpSignIn({ applicationName, initialScreen = "sign-in", onAuthenticated }: { applicationName: string; initialScreen?: "sign-in" | "forced-password-change"; onAuthenticated: () => void }) {
  const host = studioHostConfig();
  const [done, setDone] = useState(false);
  const client: LoginClient = {
    signIn: (username, password) => signIn(host.baseUrl, host.problem ? hostConfigurationMessage(host.problem) : null, username, password),
    changePassword: (currentPassword, nextPassword) => changePassword(host.baseUrl, currentPassword, nextPassword),
    requestRecovery: async (username) => {
      await post(host.baseUrl, "/api/v1/platform/identity/smp/forgot-password", { username });
    },
    resetPassword: async (username, token, password) => {
      await post(host.baseUrl, "/api/v1/platform/identity/smp/reset-password", { username, token, password });
    },
    signOut: () => signOutSmp(host.baseUrl)
  };
  if (done) return null;
  return (
    <LoginKit
      branding={applicationName === "EAOS SMP" ? { applicationName, eyebrow: "SAAS MANAGEMENT PLATFORM", headline: "Your EAOS platform, managed from one place.", description: "Manage your EAOS platform, applications, tenants and services from one secure control centre.", features: ["Manage applications, plugins and platform services", "Provision and oversee tenants and application instances", "Control access, subscriptions and platform operations"] } : { applicationName, eyebrow: "DRUCHI STUDIO WORKSPACE", headline: "Design and shape your digital workspace.", description: "Configure your application experience, create visual treatments and manage your digital presence from DruChi Studio.", features: ["Configure application settings and experiences", "Design themes and visual treatments", "Build and manage websites"] }}
      client={client}
      methods={{ password: true }}
      initialScreen={initialScreen}
      onAuthenticated={() => { setDone(true); onAuthenticated(); }}
    />
  );
}

async function signIn(baseUrl: string, configurationError: string | null, username: string, password: string): Promise<LoginResult> {
  if (configurationError) return { status: "error", message: configurationError };
  try {
    const body = await post(baseUrl, "/api/v1/platform/identity/smp/login", { username, password }) as { status?: string; accessToken?: string; restrictedToken?: string; code?: string };
    if (body.status === "password-change-required" && body.restrictedToken) {
      sessionStorage.removeItem(userIdKey);
      sessionStorage.setItem(restrictedKey, body.restrictedToken);
      sessionStorage.removeItem(accessKey);
      return { status: "password-change-required" };
    }
    if (body.status === "authenticated" && body.accessToken) {
      sessionStorage.removeItem(userIdKey);
      sessionStorage.setItem(accessKey, body.accessToken);
      sessionStorage.removeItem(restrictedKey);
      return { status: "authenticated" };
    }
    return { status: "error", message: "The sign-in response was incomplete." };
  } catch (error) {
    if (error instanceof SmpRequestError) {
      if (error.code === "invalid-credentials") return { status: "rejected", message: error.message };
      if (error.code === "account-locked") return { status: "locked", message: error.message };
      if (error.code === "account-inactive") return { status: "disabled", message: error.message };
      if (error.code === "network") return { status: "offline", message: error.message };
      return { status: "error", message: error.message };
    }
    return { status: "error", message: error instanceof Error ? error.message : "Authentication failed." };
  }
}

async function changePassword(baseUrl: string, currentPassword: string, nextPassword: string): Promise<LoginResult> {
  try {
    const token = sessionStorage.getItem(restrictedKey) ?? sessionStorage.getItem(accessKey) ?? "";
    const body = await post(baseUrl, "/api/v1/platform/identity/smp/change-password", { currentPassword, nextPassword }, token) as { status?: string; accessToken?: string };
    if (body.status === "authenticated" && body.accessToken) {
      sessionStorage.setItem(accessKey, body.accessToken);
      sessionStorage.removeItem(restrictedKey);
      return { status: "authenticated" };
    }
    return { status: "password-change-required" };
  } catch (error) {
    return { status: "error", message: error instanceof Error ? error.message : "The password could not be changed." };
  }
}

class SmpRequestError extends Error {
  constructor(message: string, readonly code: string) {
    super(message);
  }
}

async function post(baseUrl: string, path: string, body: unknown, token?: string): Promise<unknown> {
  let response: Response;
  try {
    response = await fetch(`${baseUrl}${path}`, {
      method: "POST",
      headers: { Accept: "application/json", "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
      body: JSON.stringify(body)
    });
  } catch {
    throw new SmpRequestError(`The application could not reach EAOS at ${baseUrl}.`, "network");
  }
  const payload: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const record = typeof payload === "object" && payload !== null ? payload as { detail?: string; code?: string } : {};
    throw new SmpRequestError(record.detail ?? "The request was rejected.", record.code ?? "error");
  }
  return payload;
}
