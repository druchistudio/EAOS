import type { ApplicationRegistration } from "@eaos/ui/runtime";

/**
 * First-party application shell defaults belong to the application composition,
 * not the reusable EAOS UI package. Installed/future applications can provide
 * their own registration without changing @eaos/ui.
 */
const APPLICATION_REGISTRATIONS: Readonly<Record<string, ApplicationRegistration>> = {
  commerce: {
    identity: { code: "commerce", displayName: "DruChi Commerce", mark: "C" },
    navigationPresentation: "tree",
    navigation: [],
    routes: [{ id: "runtime", path: "/applications/commerce/instances/:instanceId/app" }],
    panel: false
  },
  academy: {
    identity: { code: "academy", displayName: "DruChi Academy", mark: "A" },
    navigationPresentation: "tree",
    navigation: [],
    routes: [{ id: "runtime", path: "/applications/academy/instances/:instanceId/app" }],
    panel: false
  },
  smp: {
    identity: { code: "smp", displayName: "EAOS SMP", mark: "S" },
    navigationPresentation: "accordion",
    navigation: [],
    routes: [{ id: "shell", path: "/" }],
    panel: true
  },
  studio: {
    identity: { code: "studio", displayName: "DruChi Studio", mark: "D" },
    navigationPresentation: "accordion",
    navigation: [],
    routes: [{ id: "shell", path: "/" }],
    panel: true
  }
};

export function applicationRegistrationByCode(code: string): ApplicationRegistration {
  const normalized = code.trim();
  return APPLICATION_REGISTRATIONS[normalized] ?? {
    identity: { code: normalized, displayName: normalized },
    navigationPresentation: "tree",
    navigation: [],
    routes: []
  };
}
