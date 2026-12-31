import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useMemo } from "react";
import { afterEach, describe, expect, it } from "vitest";
import { createAdminDocument, createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { createAdminExperienceCache, createMemoryDocumentStore, type TenantAdminExperienceState } from "@eaos/ui/admin-experience";
import { TenantAdminExperienceSettings } from "./TenantAdminExperienceSettings";
import { useTenantAdminExperience } from "./use-tenant-admin-experience";

afterEach(cleanup);

function state(capabilities: Partial<TenantAdminExperienceState["capabilities"]> = {}): TenantAdminExperienceState {
  return {
    applicationCode: "commerce",
    tenantId: "tenant-a",
    capabilities: { templateSelection: false, themeSelection: true, themeCustomization: true, treatmentCustomization: false, userOverride: false, ...capabilities },
    selection: null,
    eTag: "\"abc\"",
    effective: {
      template: { assetType: "AdminTemplate", assetKey: "compact", versionId: "11111111-1111-1111-1111-111111111111", version: "1.0.0", source: "application-default", document: { layoutTemplateId: "compact-sidebar" } },
      layoutTemplateId: "compact-sidebar",
      theme: { assetType: "Theme", assetKey: "harbor", versionId: "22222222-2222-2222-2222-222222222222", version: "1.0.0", source: "application-default", document: createDefaultThemeDefinition() as unknown as Record<string, unknown> },
      treatment: { assetType: "VisualTreatment", assetKey: "calm", versionId: "33333333-3333-3333-3333-333333333333", version: "1.0.0", source: "application-default", document: createAdminDocument() as unknown as Record<string, unknown> },
      themeOverrides: null,
      treatmentOverrides: null,
      diagnostics: []
    },
    available: { templates: [], themes: [], treatments: [] },
    upgrades: [],
    catalogueETag: "\"cat\"",
    resolvedAtUtc: "2026-12-17T00:00:00Z"
  };
}

interface Call { readonly method: string; readonly ifMatch: string | null; readonly body: unknown }

function harnessFetch(initial: unknown): { fetchImpl: typeof fetch; calls: Call[] } {
  const calls: Call[] = [];
  const fetchImpl = (async (_url: string, init: RequestInit = {}) => {
    const headers = (init.headers ?? {}) as Record<string, string>;
    const method = init.method ?? "GET";
    calls.push({ method, ifMatch: headers["If-Match"] ?? null, body: init.body ? JSON.parse(String(init.body)) : null });
    const body = method === "PUT" ? { ...(initial as object), eTag: "\"next\"" } : initial;
    return new Response(JSON.stringify(body), { status: 200, headers: { "Content-Type": "application/json", ETag: "\"abc\"" } });
  }) as unknown as typeof fetch;
  return { fetchImpl, calls };
}

function Harness({ fetchImpl }: { fetchImpl: typeof fetch }) {
  const cache = useMemo(() => createAdminExperienceCache({ documents: createMemoryDocumentStore() }), []);
  const experience = useTenantAdminExperience({ hostUrl: "http://host.test", tenantId: "tenant-a", applicationCode: "commerce", instanceId: "inst-1", fetchImpl, cache });
  return (
    <>
      <p data-testid="layout">{experience.applied.layoutTemplateId}</p>
      <p data-testid="status">{experience.status}</p>
      <TenantAdminExperienceSettings experience={experience} />
    </>
  );
}

describe("tenant Admin Experience settings", () => {
  it("applies the governed layout through the existing layout template ids", async () => {
    render(<Harness fetchImpl={harnessFetch(state()).fetchImpl} />);
    await waitFor(() => expect(screen.getByTestId("layout").textContent).toBe("compact-sidebar"));
  });

  it("treats an unusable response as no experience and keeps the platform fallback", async () => {
    render(<Harness fetchImpl={harnessFetch({ items: [] }).fetchImpl} />);
    await waitFor(() => expect(screen.getByTestId("status").textContent).toBe("unavailable"));
    expect(screen.getByTestId("layout").textContent).toBe("classic-sidebar");
  });

  it("rejects an off-step typography scale on the client and sends nothing", async () => {
    const { fetchImpl, calls } = harnessFetch(state());
    render(<Harness fetchImpl={fetchImpl} />);
    const input = await screen.findByLabelText("Text size");
    await userEvent.clear(input);
    await userEvent.type(input, "0.55");
    await userEvent.click(screen.getByRole("button", { name: "Save" }));
    expect((await screen.findByRole("alert")).textContent).toMatch(/0\.6 to 3\.0/);
    expect(calls.filter((call) => call.method === "PUT")).toHaveLength(0);
  });

  it("saves one global scale with the current ETag and no other typography value", async () => {
    const { fetchImpl, calls } = harnessFetch(state());
    render(<Harness fetchImpl={fetchImpl} />);
    const input = await screen.findByLabelText("Text size");
    await userEvent.clear(input);
    await userEvent.type(input, "1.5");
    await userEvent.click(screen.getByRole("button", { name: "Save" }));
    await waitFor(() => expect(calls.some((call) => call.method === "PUT")).toBe(true));
    const put = calls.find((call) => call.method === "PUT")!;
    expect(put.ifMatch).toBe("\"abc\"");
    expect(put.body).toMatchObject({ themeOverrides: { typographyScale: 1.5 } });
    expect(JSON.stringify(put.body)).not.toMatch(/font|lineHeight|letterSpacing|weight/i);
  });

  it("shows no customization controls when the application does not allow them", async () => {
    render(<Harness fetchImpl={harnessFetch(state({ themeSelection: false, themeCustomization: false })).fetchImpl} />);
    expect(await screen.findByText(/administrator manages the look/i)).toBeTruthy();
    expect(screen.queryByLabelText("Text size")).toBeNull();
  });

  it("lets a tenant choose a theme without customizing it when only theme selection is allowed", async () => {
    render(<Harness fetchImpl={harnessFetch(state({ themeSelection: true, themeCustomization: false })).fetchImpl} />);
    const theme = (await screen.findByLabelText("Theme")) as HTMLSelectElement;
    expect(theme.disabled).toBe(false);
    expect(screen.queryByLabelText("Text size")).toBeNull();
  });

  it("lets a tenant customize the theme without choosing another one when only customization is allowed", async () => {
    render(<Harness fetchImpl={harnessFetch(state({ themeSelection: false, themeCustomization: true })).fetchImpl} />);
    expect(await screen.findByLabelText("Text size")).toBeTruthy();
    expect(((await screen.findByLabelText("Theme")) as HTMLSelectElement).disabled).toBe(true);
  });
});
