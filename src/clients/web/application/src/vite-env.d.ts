/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_EAOS_HOST_URL?: string;
  readonly VITE_STUDIO_URL?: string;
  readonly VITE_EAOS_DEVELOPMENT_USER?: string;
  readonly VITE_EAOS_CLIENT_ID?: string;
  readonly VITE_EAOS_PLATFORM?: string;
  readonly VITE_SAAS_MANAGEMENT_API_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
