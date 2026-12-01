import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ApiClientError } from "@eaos/api-client";
import type { ApiResponse } from "@eaos/api-client";
import { AppConfigurationScreen } from "./AppConfigurationScreen";
import type { AppConfigurationApi, AppConfigurationPage, AppConfigurationRecord, AppConfigurationWrite } from "../services/appConfigurationApi";

const ownerScopes = [
  { ownerType: "Platform", enabled: true },
  { ownerType: "Tenant", enabled: false, unavailableReason: "Tenant configuration requires trusted tenant context and tenant database routing." }
];

function record(overrides: Partial<AppConfigurationRecord> = {}): AppConfigurationRecord {
  return {
    id: "11111111-1111-4111-8111-111111111111",
    ownerType: "Platform",
    scopeType: "Application",
    key: "studio.theme.mode",
    valueType: "String",
    value: "dark",
    secretReferenceConfigured: false,
    schemaVersion: 1,
    status: "Active",
    eTag: "\"AQIDBAUGBwg=\"",
    label: "Theme mode",
    description: "Studio color mode",
    updatedAtUtc: "2026-11-22T00:00:00+00:00",
    ...overrides
  };
}

function response<T>(body: T, etag?: string): ApiResponse<T> {
  return { status: 200, body, etag, correlationId: "corr-screen" };
}

function page(items: AppConfigurationRecord[], total = items.length): AppConfigurationPage {
  return { items, ownerScopes, page: 1, pageSize: 25, totalCount: total };
}

function api(overrides: Partial<AppConfigurationApi> = {}): AppConfigurationApi {
  return {
    getConfigurations: vi.fn(async () => response(page([record()]))),
    getConfiguration: vi.fn(async () => response(record(), record().eTag)),
    createConfiguration: vi.fn(async () => response(record(), record().eTag)),
    updateConfiguration: vi.fn(async () => response(record({ value: "light", eTag: "\"BQIDBAUGBwg=\"" }), "\"BQIDBAUGBwg=\"")),
    deprecateConfiguration: vi.fn(async () => response(record({ status: "Deprecated" }), "\"CQIDBAUGBwg=\"")),
    ...overrides
  };
}

describe("AppConfiguration screen", () => {
  it("shows a loading state and then the API records", async () => {
    let resolveList: (value: ApiResponse<AppConfigurationPage>) => void = () => undefined;
    const pending = new Promise<ApiResponse<AppConfigurationPage>>(resolve => { resolveList = resolve; });
    render(<AppConfigurationScreen api={api({ getConfigurations: vi.fn(() => pending) })} />);
    expect(screen.getByRole("status").textContent).toContain("Loading configuration");
    expect(screen.queryByText("DruChi Commerce")).toBeNull();
    resolveList(response(page([record()])));
    expect(await screen.findByText("Theme mode")).toBeTruthy();
    expect(screen.getByText("studio.theme.mode")).toBeTruthy();
    expect(screen.getByText("Studio color mode")).toBeTruthy();
    expect(screen.getByText(/Tenant configuration is not enabled/)).toBeTruthy();
  });

  it("shows an empty state and sends search, scope and page filters to the API", async () => {
    const list = vi.fn(async () => response(page([])));
    const client = api({ getConfigurations: list });
    render(<AppConfigurationScreen api={client} />);
    expect(await screen.findByText("No platform configuration has been created yet.")).toBeTruthy();
    await userEvent.type(screen.getByLabelText("Search configuration"), "theme");
    await userEvent.selectOptions(screen.getByLabelText("Scope filter"), "Module");
    await waitFor(() => expect(list).toHaveBeenCalledWith(expect.objectContaining({ search: "theme", scopeType: "Module", page: 1, pageSize: 25 })));
  });

  it("creates a configuration and keeps the form when the key conflicts", async () => {
    const user = userEvent.setup();
    const created = record({ id: "22222222-2222-4222-8222-222222222222", key: "studio.locale.default", label: "Default locale" });
    const createConfiguration = vi.fn()
      .mockRejectedValueOnce(new ApiClientError({ message: "conflict", status: 409, code: "CONFIGURATION_KEY_CONFLICT", title: "Configuration key conflict", detail: "A configuration already exists for this owner, scope, and key." }))
      .mockResolvedValueOnce(response(created, created.eTag));
    render(<AppConfigurationScreen api={api({ getConfigurations: vi.fn(async () => response(page([]))), createConfiguration })} />);
    await user.click((await screen.findAllByRole("button", { name: "Add configuration" }))[0]);
    await user.type(screen.getByLabelText("Display label"), "Default locale");
    await user.type(screen.getByLabelText("Configuration key"), "studio.locale.default");
    await user.type(screen.getByLabelText("Value"), "en");
    await user.click(screen.getByRole("button", { name: "Save configuration" }));
    expect(await screen.findByText(/already exists/)).toBeTruthy();
    expect(screen.getByLabelText("Display label")).toHaveProperty("value", "Default locale");
    expect(createConfiguration).toHaveBeenCalledTimes(1);
    const payload = createConfiguration.mock.calls[0][0] as AppConfigurationWrite;
    expect(payload).not.toHaveProperty("ownerId");
    await user.click(screen.getByRole("button", { name: "Save configuration" }));
    expect(await screen.findByText("Configuration created.")).toBeTruthy();
  });

  it("updates with the current ETag and stops on a stale precondition until reload", async () => {
    const user = userEvent.setup();
    const current = record();
    const updateConfiguration = vi.fn()
      .mockRejectedValueOnce(new ApiClientError({ message: "stale", status: 412, code: "STALE_ROW_VERSION", title: "Precondition failed", detail: "The configuration changed." }))
      .mockResolvedValueOnce(response(record({ label: "Theme mode updated", eTag: "\"BQIDBAUGBwg=\"" }), "\"BQIDBAUGBwg=\""));
    const getConfiguration = vi.fn(async () => response(record({ eTag: "\"BQIDBAUGBwg=\"" }), "\"BQIDBAUGBwg=\""));
    render(<AppConfigurationScreen api={api({ updateConfiguration, getConfiguration })} />);
    await user.click(await screen.findByRole("button", { name: "Edit Theme mode" }));
    const label = screen.getByLabelText("Display label");
    await user.clear(label);
    await user.type(label, "Theme mode updated");
    await user.click(screen.getByRole("button", { name: "Save configuration" }));
    expect((await screen.findByRole("alert")).textContent).toMatch(/changed elsewhere/);
    expect(updateConfiguration).toHaveBeenCalledWith(current.id, expect.objectContaining({ label: "Theme mode updated" }), current.eTag);
    expect(screen.getByRole("button", { name: "Save configuration" })).toHaveProperty("disabled", true);
    expect(screen.getByLabelText("Display label")).toHaveProperty("value", "Theme mode updated");
    await user.click(screen.getByRole("button", { name: "Reload latest" }));
    await user.click(await screen.findByRole("button", { name: "Save configuration" }));
    await waitFor(() => expect(updateConfiguration).toHaveBeenLastCalledWith(current.id, expect.objectContaining({ label: "Theme mode updated" }), "\"BQIDBAUGBwg=\""));
  });

  it("requests the next page from the API", async () => {
    const user = userEvent.setup();
    const list = vi.fn(async () => response(page([record()], 30)));
    render(<AppConfigurationScreen api={api({ getConfigurations: list })} />);
    await screen.findByText("Theme mode");
    await user.click(screen.getByRole("button", { name: "Next" }));
    await waitFor(() => expect(list).toHaveBeenCalledWith(expect.objectContaining({ page: 2, pageSize: 25 })));
  });

  it("reports a missing concurrency token once", async () => {
    const user = userEvent.setup();
    const diagnostic = vi.spyOn(console, "error").mockImplementation(() => undefined);
    const updateConfiguration = vi.fn(async () => {
      throw new ApiClientError({ message: "missing", status: 428, code: "PRECONDITION_REQUIRED", title: "Precondition required", detail: "If-Match is required." });
    });
    render(<AppConfigurationScreen api={api({ updateConfiguration })} />);
    await user.click(await screen.findByRole("button", { name: "Edit Theme mode" }));
    await user.click(screen.getByRole("button", { name: "Save configuration" }));
    expect(await screen.findByText(/concurrency token was missing/)).toBeTruthy();
    expect(updateConfiguration).toHaveBeenCalledTimes(1);
    expect(diagnostic).toHaveBeenCalledWith("App configuration precondition missing", expect.objectContaining({ code: "PRECONDITION_REQUIRED" }));
    expect(JSON.stringify(diagnostic.mock.calls)).not.toContain("dark");
    diagnostic.mockRestore();
  });

  it("confirms deprecation and does not offer deletion", async () => {
    const user = userEvent.setup();
    const deprecateConfiguration = vi.fn(async () => response(record({ status: "Deprecated" })));
    render(<AppConfigurationScreen api={api({ deprecateConfiguration })} />);
    expect(screen.queryByRole("button", { name: /Delete/ })).toBeNull();
    await user.click(await screen.findByRole("button", { name: "Deprecate Theme mode" }));
    expect(screen.getByRole("dialog", { name: "Deprecate Theme mode" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Deprecate configuration" }));
    await waitFor(() => expect(deprecateConfiguration).toHaveBeenCalledWith(record().id, record().eTag));
    expect(await screen.findByText(/remains available/)).toBeTruthy();
  });

  it("renders secret references safely and retries a network failure", async () => {
    const user = userEvent.setup();
    const secret = record({
      key: "studio.secret",
      label: "Secret setting",
      valueType: "SecretReference",
      value: undefined,
      secretReferenceConfigured: true
    });
    const getConfigurations = vi.fn()
      .mockRejectedValueOnce(new ApiClientError({ message: "offline", status: 0, code: "NETWORK_FAILURE", title: "Network failure", network: true }))
      .mockResolvedValueOnce(response(page([secret])));
    render(<AppConfigurationScreen api={api({ getConfigurations })} />);
    expect(await screen.findByText("The SaaS Management API could not be reached.")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Retry" }));
    expect(await screen.findByText("Secret reference configured")).toBeTruthy();
    expect(document.body.textContent).not.toContain("secretref:");
    expect(screen.getByRole("button", { name: "Edit Secret setting" })).toHaveProperty("disabled", true);
  });

  it("explains a missing development identity and a disabled tenant capability", async () => {
    const getConfigurations = vi.fn(async () => {
      throw new ApiClientError({
        message: "disabled",
        status: 501,
        code: "FEATURE_NOT_ENABLED",
        title: "Feature not enabled",
        detail: "Tenant and product configuration requires trusted tenant context and tenant database routing, which are not implemented."
      });
    });
    const { unmount } = render(<AppConfigurationScreen api={api({ getConfigurations })} />);
    expect(await screen.findByText(/tenant database routing/)).toBeTruthy();
    unmount();
    render(<AppConfigurationScreen api={api({
      getConfigurations: vi.fn(async () => {
        throw new ApiClientError({ message: "auth", status: 401, code: "AUTHENTICATION_REQUIRED", title: "Authentication required" });
      })
    })} />);
    expect(await screen.findByText(/development identity is unavailable or disabled/)).toBeTruthy();
  });
});
