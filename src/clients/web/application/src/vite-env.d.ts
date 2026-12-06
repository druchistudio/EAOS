/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_EAOS_HOST_URL?: string;
  readonly VITE_STUDIO_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
