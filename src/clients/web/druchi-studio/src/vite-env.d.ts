/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_SAAS_MANAGEMENT_API_URL?: string;
  readonly VITE_EAOS_HOST_URL?: string;
  readonly VITE_EAOS_ENTRY?: "studio" | "smp";
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}

declare const __EAOS_HOST_LAUNCH_URL__: string;
