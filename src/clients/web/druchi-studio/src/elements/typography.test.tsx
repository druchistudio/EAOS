import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import {
  Typography,
  TypographyProvider,
  TypographySettings,
  normalizeTypographySize,
  validateTypographyOverrides
} from "@eaos/ui";
import { UserSettingsProvider } from "@eaos/ui/user-settings";

describe("semantic typography", () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  it("clamps and rounds role sizes to the supported 0.6rem–3rem range", () => {
    expect(normalizeTypographySize(0.2)).toBe(0.6);
    expect(normalizeTypographySize(0.73)).toBe(0.725);
    expect(normalizeTypographySize(3.4)).toBe(3);
  });

  it("accepts only registered roles and valid rem values", () => {
    expect(validateTypographyOverrides({
      "page-title": 2.1,
      "body": 1.1,
      "unknown-role": 1.2,
      "form-label": 3.5
    })).toEqual({ "page-title": 2.1, "body": 1.1 });
  });

  it("renders text through a required semantic role", () => {
    render(<Typography variant="page-title" as="h1">Products</Typography>);
    const heading = screen.getByRole("heading", { name: "Products" });
    expect(heading.getAttribute("data-typography-role")).toBe("page-title");
    expect(heading.style.fontSize).toBe("var(--eaos-typography-page-title-user-size,var(--eaos-typography-page-title-default-size,var(--eaos-role-page-header-text-size,1.25rem)))");
  });

  it("uses application defaults and prevents arbitrary font-size overrides", () => {
    render(
      <TypographyProvider applicationDefaults={{ "page-title": { defaultSizeRem: 2.25 } }}>
        <Typography variant="page-title" as="h1" style={{ fontSize: "9px" }}>Products</Typography>
      </TypographyProvider>
    );
    expect(document.querySelector("style[data-eaos-typography-contract]")?.textContent).toContain("--eaos-typography-page-title-default-size:2.25rem");
  });

  it("maps semantic roles to the existing EAOS theme typography contract", () => {
    render(<Typography variant="button-label">Save</Typography>);
    const label = screen.getByText("Save");
    expect(label.style.fontSize).toBe("var(--eaos-typography-button-label-user-size,var(--eaos-typography-button-label-default-size,var(--eaos-role-button-text-size,0.875rem)))");
    expect(label.getAttribute("data-typography-role")).toBe("button-label");
  });

  it("publishes semantic role CSS for shared controls and user overrides", () => {
    localStorage.setItem("test.typography", JSON.stringify({ "button-label": 2.125 }));
    render(
      <TypographyProvider storageKey="test.typography">
        <button data-typography-role="button-label">Save</button>
      </TypographyProvider>
    );
    const stylesheet = document.querySelector("style[data-eaos-typography-contract]")?.textContent ?? "";
    expect(stylesheet).toContain('[data-typography-role="button-label"]');
    expect(stylesheet).toContain("--eaos-typography-button-label-user-size:2.125rem");
  });

  it("persists semantic role overrides through the authenticated User Settings provider", async () => {
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      if (init?.method === "PUT") {
        return new Response(JSON.stringify({
          id: 1,
          userId: "smp-user-1",
          category: "appearance",
          settingKey: "typography.roles",
          settingValue: { "page-title": 2.25 },
          schemaVersion: 1,
          createdAt: "2026-12-25T00:00:00Z",
          updatedAt: "2026-12-25T00:00:00Z",
          rowVersion: "row-1"
        }), { status: 200, headers: { "Content-Type": "application/json" } });
      }
      return new Response(JSON.stringify({ settings: [] }), { status: 200, headers: { "Content-Type": "application/json" } });
    });

    render(
      <UserSettingsProvider
        scope={{ userId: "smp-user-1", applicationCode: "smp", instanceId: "smp" }}
        hostUrl="https://eaos.example"
        endpoint="management"
        fetchImpl={fetchImpl as typeof fetch}
        enabled
      >
        <TypographyProvider storageKey="test.account-typography">
          <Typography variant="page-title" as="h1">Products</Typography>
          <TypographySettings roles={["page-title"]} />
        </TypographyProvider>
      </UserSettingsProvider>
    );

    const slider = await screen.findByRole("slider", { name: "page-title font size in rem" });
    fireEvent.change(slider, { target: { value: "2.25" } });
    await waitFor(() => expect(fetchImpl).toHaveBeenCalledWith(
      "https://eaos.example/api/v1/platform/runtime/instances/smp/user-settings/appearance/typography.roles?applicationCode=smp",
      expect.objectContaining({ method: "PUT" })
    ));
    await waitFor(() => expect(document.querySelector("style[data-eaos-typography-contract]")?.textContent).toContain("--eaos-typography-page-title-user-size:2.25rem"));
    expect(localStorage.getItem("test.account-typography")).toBeNull();
  });

  it("saves role overrides locally and applies them to semantic text", async () => {
    render(
      <TypographyProvider storageKey="test.typography">
        <Typography variant="page-title" as="h1">Products</Typography>
        <TypographySettings roles={["page-title"]} />
      </TypographyProvider>
    );
    const slider = screen.getByRole("slider", { name: "page-title font size in rem" });
    fireEvent.change(slider, { target: { value: "2.25" } });
    await waitFor(() => expect(JSON.parse(localStorage.getItem("test.typography") ?? "{}")["page-title"]).toBe(2.25));
    await waitFor(() => expect(document.querySelector("style[data-eaos-typography-contract]")?.textContent).toContain("--eaos-typography-page-title-user-size:2.25rem"));
  });
});
