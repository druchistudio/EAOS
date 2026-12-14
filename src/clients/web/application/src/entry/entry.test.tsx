import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import App from "../App";
import { createMemoryHistory } from "../router/history";
import { clearSessionToken } from "./discoveryApi";

const commerceWorkspaces = {
  applicationCode: "commerce",
  applicationName: "DruChi Commerce",
  organizations: [
    {
      tenantId: "tenant-north",
      organizationName: "North Retail",
      instances: [
        { instanceId: "commerce-main001", organizationName: "North Retail", displayName: "main-store", code: "main-store", applicationName: "DruChi Commerce", availability: "available", canOpen: true },
        { instanceId: "commerce-branch001", organizationName: "North Retail", displayName: "branch-01", code: "branch-01", applicationName: "DruChi Commerce", availability: "available", canOpen: true },
        { instanceId: "commerce-wholesale", organizationName: "North Retail", displayName: "wholesale", code: "wholesale", applicationName: "DruChi Commerce", availability: "suspended", canOpen: false }
      ]
    }
  ]
};

describe("application entry", () => {
  it("verifies a contact, shows only the installed application's workspaces, and keeps window notes independent", async () => {
    clearSessionToken();
    const user = userEvent.setup();
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes("/development/application-context")) return json({ resolution: "development-only", authoritativeSource: "server-configuration", productionAuthentication: "not-implemented", tenant: { id: "dev-tenant", displayName: "Development Tenant" }, applications: [] });
      if (url.endsWith("/discovery")) return json({ status: "verification-sent", message: "If this contact is registered, a verification code has been sent." });
      if (url.endsWith("/discovery/verify")) {
        expect(String(init?.body)).not.toContain("applicationCode");
        return json({ sessionToken: "session-token", expiresAt: "2026-12-09T12:00:00Z" });
      }
      if (url.includes("/workspaces?")) {
        expect(url).toContain("clientId=druchi-commerce-desktop");
        expect(new Headers(init?.headers).get("Authorization")).toBe("Bearer session-token");
        return json(commerceWorkspaces);
      }
      if (url.endsWith("/workspaces/open")) return json({ instanceId: "commerce-main001", tenantId: "tenant-north", applicationCode: "commerce", applicationName: "DruChi Commerce", organizationName: "North Retail", displayName: "main-store", availability: "available" });
      return json({ title: "missing", status: 404, detail: "missing" }, 404);
    });

    render(<App history={createMemoryHistory("/")} fetchImpl={fetchImpl as typeof fetch} platform="desktop" clientId="druchi-commerce-desktop" hostUrl="http://localhost:5000" />);
    const contact = await screen.findByLabelText(/Email address or mobile number/);
    expect(document.activeElement).toBe(contact);
    await user.type(contact, "a@b");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(screen.getByText(/valid email address/)).toBeTruthy();
    await user.clear(contact);
    await user.type(contact, "asha@example.com");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(await screen.findByText(/verification code has been sent/)).toBeTruthy();
    expect(screen.getByRole("button", { name: /Resend code/ })).toBeTruthy();
    await user.type(screen.getByLabelText(/Verification code/), "123456");
    await user.click(screen.getByRole("button", { name: "Verify" }));

    expect(await screen.findByRole("heading", { name: "DruChi Commerce — Select Workspace" })).toBeTruthy();
    expect(screen.getAllByText("North Retail").length).toBeGreaterThan(0);
    expect(screen.getAllByText("wholesale").length).toBeGreaterThan(0);
    expect(screen.getByText("Suspended")).toBeTruthy();
    expect(screen.queryByText("DruChi Academic")).toBeNull();
    expect(screen.queryByText(/database/i)).toBeNull();
    const opens = screen.getAllByRole("button", { name: "Open" });
    expect(opens).toHaveLength(3);
    expect(opens[2]?.hasAttribute("disabled")).toBe(true);
    await user.click(opens[0]!);
    const note = await screen.findByLabelText("Note for this workspace");
    await user.type(note, "Main note");
    expect(screen.getByDisplayValue("Main note")).toBeTruthy();
  });

  it("switches a mobile workspace without dropping the other instance queue", async () => {
    clearSessionToken();
    const user = userEvent.setup();
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes("/development/application-context")) return json({ resolution: "development-only", authoritativeSource: "server-configuration", productionAuthentication: "not-implemented", tenant: { id: "dev-tenant", displayName: "Development Tenant" }, applications: [] });
      if (url.endsWith("/discovery")) return json({ status: "verification-sent", message: "If this contact is registered, a verification code has been sent." });
      if (url.endsWith("/discovery/verify")) return json({ sessionToken: "session-token", expiresAt: "2026-12-09T12:00:00Z" });
      if (url.includes("/workspaces?")) return json({
        applicationCode: "academy",
        applicationName: "DruChi Academic",
        organizations: [{
          tenantId: "tenant-north",
          organizationName: "North Retail",
          instances: [
            { instanceId: "academy-main0001", organizationName: "North Retail", displayName: "campus", code: "campus", applicationName: "DruChi Academic", availability: "available", canOpen: true },
            { instanceId: "academy-branch01", organizationName: "North Retail", displayName: "branch", code: "branch", applicationName: "DruChi Academic", availability: "available", canOpen: true }
          ]
        }]
      });
      if (url.endsWith("/workspaces/open")) {
        const body = JSON.parse(String(init?.body)) as { instanceId?: string };
        const displayName = body.instanceId === "academy-branch01" ? "branch" : "campus";
        return json({ instanceId: body.instanceId, tenantId: "tenant-north", applicationCode: "academy", applicationName: "DruChi Academic", organizationName: "North Retail", displayName, availability: "available" });
      }
      return json({ title: "missing", status: 404, detail: "missing" }, 404);
    });

    render(<App history={createMemoryHistory("/")} fetchImpl={fetchImpl as typeof fetch} platform="mobile" clientId="druchi-academic-mobile" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("heading", { name: "Welcome to DruChi Academic" })).toBeTruthy();
    expect(screen.queryByText("DruChi Commerce")).toBeNull();
    await user.type(screen.getByLabelText(/Email address or mobile number/), "+919876543210");
    await user.tab();
    expect(document.activeElement).toHaveProperty("tagName", "BUTTON");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    await user.type(await screen.findByLabelText(/Verification code/), "123456");
    await user.click(screen.getByRole("button", { name: "Verify" }));
    const firstOpen = await screen.findAllByRole("button", { name: "Open" });
    await user.click(firstOpen[0]!);
    expect(await screen.findByRole("heading", { name: "North Retail" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Switch workspace" }));
    const buttons = screen.getAllByRole("button", { name: "Open" });
    await user.click(buttons[1]!);
    expect(await screen.findByRole("article", { name: "branch" })).toBeTruthy();
    expect(screen.queryByRole("article", { name: "campus" })).toBeNull();
  });
});

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}
