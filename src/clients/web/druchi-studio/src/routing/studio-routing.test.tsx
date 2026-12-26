import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import { selectedApplicationStorageKey } from "../platform/eaosHostConfig";

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json" }
  });
}

function draft(applicationId: string, name: string) {
  return {
    applicationId,
    code: applicationId,
    name,
    version: "1.0.0",
    metadataNamespace: applicationId,
    description: "",
    revision: 1,
    entities: [],
    plugins: []
  };
}

function installFetch(options?: { applications?: "ok" | "down" }) {
  const applications = options?.applications ?? "ok";
  vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
    const url = input instanceof Request ? input.url : String(input);
    if (url.includes("/api/v1/platform/identity/smp/session")) return json({});
    if (url.includes("/api/v1/app-configurations"))
      return json({ items: [], ownerScopes: [], page: 1, pageSize: 25, totalCount: 0 });
    if (applications === "down" && url.includes("/api/v1/platform/authoring"))
      throw new TypeError("Failed to fetch");
    if (url.endsWith("/api/v1/platform/authoring/applications"))
      return json({
        items: [
          draft("druchi-academy", "DruChi Academy"),
          draft("druchi-commerce", "DruChi Commerce")
        ]
      });
    if (url.includes("/api/v1/platform/authoring/plugins"))
      return json({ items: [] });
    return json({ title: "Not found" }, 404);
  }));
}

function openAt(path: string) {
  // Keep route tests independent of the developer's local launch profile.
  vi.stubEnv("VITE_EAOS_HOST_URL", "http://host.test");
  vi.stubEnv("VITE_SAAS_MANAGEMENT_API_URL", "http://saas.test");
  if (path.startsWith("/admin")) sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
  window.history.replaceState(null, "", path);
  return render(<App />);
}

describe("studio route restoration", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.unstubAllEnvs();
    localStorage.clear();
    sessionStorage.clear();
    window.history.replaceState(null, "", "/");
  });

  it("serves the public landing page at the root URL", async () => {
    installFetch();
    openAt("/");
    expect(await screen.findByRole("heading", { name: /Create a website that grows with your business/ })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Sign in" })).toBeTruthy();
    expect(window.location.pathname).toBe("/");
  });

  it.each([
    ["/admin/app-configuration", "App Configuration"],
    ["/admin/theme-builder", "Theme Designer"],
    ["/admin/visual-studio", "Visual Studio"],
    ["/admin/websites", "Website platform"],
    ["/admin/applications", "Applications"],
    ["/admin/plugins", "Plugins"],
    ["/admin/models", "Models"],
    ["/admin/metadata", "Metadata"],
    ["/admin/preview", "Preview"],
    ["/admin/payments", "Payment verification"]
  ])("initializes %s on its own page", async (path, heading) => {
    installFetch();
    openAt(path);
    expect(await screen.findByRole("heading", { name: heading })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Good morning, Admin" })).toBeNull();
    expect(window.location.pathname).toBe(path);
  });

  it("redirects the legacy Components URL into the Web Studio workspace", async () => {
    installFetch();
    openAt("/admin/components");
    expect(await screen.findByRole("heading", { name: "Elements Library" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/web-studio");
  });

  it("redirects the legacy Blocks URL into the Blocks preview workspace", async () => {
    installFetch();
    openAt("/admin/blocks");
    expect(await screen.findByRole("heading", { name: "Blocks Library" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/web-studio");
  });

  it("keeps the current page when the application loads on that URL", async () => {
    installFetch();
    const theme = openAt("/admin/theme-builder");
    expect(await screen.findByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/theme-builder");
    theme.unmount();

    const applications = openAt("/admin/applications");
    expect(await screen.findByRole("heading", { name: "Applications" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/applications");
    applications.unmount();

    openAt("/admin/plugins");
    expect(await screen.findByRole("heading", { name: "Plugins" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/plugins");
  });

  it("navigates between sections and restores them with back and forward", async () => {
    installFetch();
    const user = userEvent.setup();
    openAt("/admin");
    await screen.findByRole("button", { name: "Theme Designer" });
    await user.click(screen.getByRole("button", { name: "Theme Designer" }));
    expect(await screen.findByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/theme-builder");

    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    await user.click(screen.getByRole("button", { name: "Applications" }));
    expect(await screen.findByRole("heading", { name: "Applications" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/applications");

    window.history.back();
    expect(await screen.findByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/theme-builder");

    window.history.forward();
    expect(await screen.findByRole("heading", { name: "Applications" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/applications");
  });

  it("restores the selected application without leaving the requested page", async () => {
    installFetch();
    sessionStorage.setItem(selectedApplicationStorageKey, "druchi-commerce");
    openAt("/admin/plugins");
    expect(await screen.findByRole("heading", { name: "Plugin catalogue" })).toBeTruthy();
    expect(screen.queryByText(/Plugins loaded for/)).toBeNull();
    expect(window.location.pathname).toBe("/admin/plugins");
    expect(sessionStorage.getItem(selectedApplicationStorageKey)).toBe("druchi-commerce");
    expect(screen.queryByRole("heading", { name: "Good morning, Admin" })).toBeNull();
  });

  it("keeps a valid plugins URL when no application is selected", async () => {
    installFetch();
    openAt("/admin/plugins");
    expect(await screen.findByText("No plugin has been saved in the catalogue.")).toBeTruthy();
    expect(screen.queryByText("Application not selected.")).toBeNull();
    expect(window.location.pathname).toBe("/admin/plugins");
  });

  it("keeps Theme Designer open when optional browser theme state is missing", async () => {
    installFetch();
    localStorage.clear();
    openAt("/admin/theme-builder");
    expect(await screen.findByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/theme-builder");
  });

  it("stays on Applications when the host cannot be reached", async () => {
    installFetch({ applications: "down" });
    openAt("/admin/applications");
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect(screen.getByRole("heading", { name: "Applications" })).toBeTruthy();
    expect(window.location.pathname).toBe("/admin/applications");
    expect(screen.queryByRole("heading", { name: "Good morning, Admin" })).toBeNull();
  });

  it("shows Not Found for an unknown URL and does not redirect home", async () => {
    installFetch();
    openAt("/studio/theme-builder");
    expect(await screen.findByRole("heading", { name: "Page not found" })).toBeTruthy();
    expect(screen.getByText("No DruChi Studio page is registered at /studio/theme-builder.")).toBeTruthy();
    await waitFor(() => expect(window.location.pathname).toBe("/studio/theme-builder"));
    expect(screen.queryByRole("heading", { name: "Good morning, Admin" })).toBeNull();
  });
});
