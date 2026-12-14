import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

const studioDir = path.dirname(fileURLToPath(import.meta.url));

function readEaosHostLaunchUrl(): string {
  const launchPath = path.resolve(studioDir, "../../../server/EAOS.Host/Properties/launchSettings.json");
  try {
    const document = JSON.parse(fs.readFileSync(launchPath, "utf8")) as {
      profiles?: { "EAOS.Host"?: { applicationUrl?: string } };
    };
    const raw = document.profiles?.["EAOS.Host"]?.applicationUrl ?? "";
    const urls = raw.split(";").map(item => item.trim()).filter(item => item.length > 0);
    return urls.find(item => item.startsWith("http://") || item.startsWith("https://")) ?? "";
  } catch {
    return "";
  }
}

export default defineConfig(({ mode }) => ({
  plugins: [react(), tailwindcss()],
  define: {
    __EAOS_HOST_LAUNCH_URL__: JSON.stringify(readEaosHostLaunchUrl()),
    ...(mode === "smp" ? { "import.meta.env.VITE_EAOS_ENTRY": JSON.stringify("smp") } : {})
  },
  server: { port: 5173, strictPort: true },
  test: {
    environment: "jsdom",
    setupFiles: "./src/test/setup.ts",
    testTimeout: 20000,
    env: {
      VITE_SAAS_MANAGEMENT_API_URL: "http://saas.test",
      VITE_EAOS_HOST_URL: "http://host.test"
    }
  }
}));
