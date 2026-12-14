import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { LoginKit, PASSWORD_RULE, passwordAccepted, type LoginClient } from "@eaos/identity-ui-kit";

const client: LoginClient = {
  signIn: vi.fn<LoginClient["signIn"]>(async () => ({ status: "authenticated" })),
  changePassword: vi.fn<LoginClient["changePassword"]>(async () => ({ status: "authenticated" })),
  requestRecovery: vi.fn<LoginClient["requestRecovery"]>(async () => undefined),
  resetPassword: vi.fn<LoginClient["resetPassword"]>(async () => undefined),
  signOut: vi.fn<LoginClient["signOut"]>(async () => undefined)
};

describe("shared login kit", () => {
  it("shows the approved password rule and blocks a password that misses a category", async () => {
    const user = userEvent.setup();
    const change = vi.fn(async () => ({ status: "authenticated" as const }));
    render(<LoginKit branding={{ applicationName: "EAOS SMP" }} client={{ ...client, changePassword: change }} initialScreen="forced-password-change" />);
    expect(screen.getByRole("heading", { name: "Change your password" })).toBeTruthy();
    expect(screen.getByText(PASSWORD_RULE)).toBeTruthy();
    expect(passwordAccepted("Ab1!")).toBe(false);
    expect(passwordAccepted("Alpha1!")).toBe(true);
    await user.type(screen.getByLabelText(/Current password/), "Alpha1!");
    await user.type(screen.getByLabelText(/New password/), "short");
    await user.click(screen.getByRole("button", { name: "Change password" }));
    expect(change).not.toHaveBeenCalled();
    expect(screen.getAllByText(PASSWORD_RULE).length).toBeGreaterThan(0);
  });

  it("uses the same kit for SMP branding and for a locked account", () => {
    const { rerender } = render(<LoginKit branding={{ applicationName: "EAOS SMP" }} client={client} />);
    expect(screen.getByRole("heading", { name: "Sign in to EAOS SMP" })).toBeTruthy();
    rerender(<LoginKit branding={{ applicationName: "DruChi Commerce" }} client={client} initialScreen="locked" />);
    expect(screen.getByRole("heading", { name: "Account locked" })).toBeTruthy();
    rerender(<LoginKit branding={{ applicationName: "DruChi Academic" }} client={client} initialScreen="offline" />);
    expect(screen.getByRole("heading", { name: "Network unavailable" })).toBeTruthy();
    rerender(<LoginKit branding={{ applicationName: "DruChi Academic" }} client={client} initialScreen="session-expired" />);
    expect(screen.getByRole("heading", { name: "Session expired" })).toBeTruthy();
  });
});
