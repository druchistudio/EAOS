export type StorageAssurance = "unprotected" | "platform-protected" | "unavailable";

export interface PlatformCredentialStore {
  readonly platform: "web" | "tauri" | "android";
  readonly assurance: StorageAssurance;
  readonly limitation: string;
  get(key: string): Promise<string | null>;
  set(key: string, value: string): Promise<void>;
}

export function offlineWriteAllowed(assurance: StorageAssurance, state: "valid" | "grace" | "expired"): boolean {
  return assurance === "platform-protected" && state === "valid";
}

export function createWebSessionStore(storage: Storage): PlatformCredentialStore {
  return {
    platform: "web",
    assurance: "unprotected",
    limitation: "Browser storage can be edited by the person at the computer. Offline writes stay disabled. A signed snapshot still cannot authorize a different user.",
    async get(key) { return storage.getItem(key); },
    async set(key, value) { storage.setItem(key, value); }
  };
}

export function createTauriSessionStore(): PlatformCredentialStore {
  return {
    platform: "tauri",
    assurance: "unavailable",
    limitation: "The Tauri shell in this repository is a boundary only. Platform-protected credential storage is not installed, so offline authorization is not verified on the desktop.",
    async get() { return null; },
    async set() { throw new Error("Tauri secure storage is not configured."); }
  };
}

export function createAndroidSessionStore(): PlatformCredentialStore {
  return {
    platform: "android",
    assurance: "unavailable",
    limitation: "The Android Capacitor shell in this repository is a boundary only. Device authentication and secure storage are not installed, so offline authorization is not verified on Android.",
    async get() { return null; },
    async set() { throw new Error("Android secure storage is not configured."); }
  };
}
