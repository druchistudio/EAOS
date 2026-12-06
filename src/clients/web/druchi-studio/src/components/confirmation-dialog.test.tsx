import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { confirmationMatches, DestructiveConfirmationDialog } from "./DestructiveConfirmationDialog";
import { StatusBanner } from "./StatusBanner";

describe("confirmation matching", () => {
  it("requires a trimmed case-sensitive exact value", () => {
    expect(confirmationMatches("DruChi Commerce", "  DruChi Commerce  ")).toBe(true);
    expect(confirmationMatches("DruChi Commerce", "druchi commerce")).toBe(false);
    expect(confirmationMatches("DruChi Commerce", "")).toBe(false);
    expect(confirmationMatches("DruChi Commerce", "DruChi Commerce ")).toBe(true);
  });
});

describe("DestructiveConfirmationDialog", () => {
  it("keeps confirm disabled until the exact name is entered and calls confirm once", async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn();
    const onCancel = vi.fn();
    render(<DestructiveConfirmationDialog
      title="Delete Application"
      warning="You are about to permanently delete this application draft. This action cannot be undone."
      targetLabel="Application to delete"
      targetName="DruChi Commerce"
      instruction="Type the application name to confirm"
      expectedValue="DruChi Commerce"
      confirmLabel="Delete Application"
      placeholder="Enter application name"
      inputLabel="Confirm application name"
      onConfirm={onConfirm}
      onCancel={onCancel}
    />);
    const dialog = screen.getByRole("dialog", { name: "Delete Application" });
    expect(dialog.textContent).toContain("You are about to permanently delete this application draft. This action cannot be undone.");
    expect(dialog.querySelector(".destructive-dialog-title")?.textContent).toContain("Delete Application");
    const input = screen.getByLabelText("Confirm application name") as HTMLInputElement;
    expect(input.placeholder).toBe("Enter application name");
    expect(input.className).toBe("");
    expect(input.closest(".confirm-field")).toBeTruthy();
    expect((screen.getByRole("button", { name: "Delete Application" }) as HTMLButtonElement).disabled).toBe(true);
    await user.type(input, "druchi commerce");
    expect((screen.getByRole("button", { name: "Delete Application" }) as HTMLButtonElement).disabled).toBe(true);
    await user.keyboard("{Enter}");
    expect(onConfirm).not.toHaveBeenCalled();
    await user.clear(input);
    await user.type(input, "  DruChi Commerce  ");
    expect((screen.getByRole("button", { name: "Delete Application" }) as HTMLButtonElement).disabled).toBe(false);
    await user.click(screen.getByRole("button", { name: "Cancel" }));
    expect(onCancel).toHaveBeenCalledTimes(1);
    expect(onConfirm).not.toHaveBeenCalled();
  });

  it("invokes confirm once for an exact match", async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn();
    render(<DestructiveConfirmationDialog
      title="Delete Application"
      warning="You are about to permanently delete this application draft. This action cannot be undone."
      instruction="Type the application name to confirm"
      expectedValue="Studio UI Probe"
      confirmLabel="Delete Application"
      onConfirm={onConfirm}
      onCancel={() => undefined}
    />);
    await user.type(screen.getByLabelText("Type the application name to confirm"), "Studio UI Probe");
    await user.click(screen.getByRole("button", { name: "Delete Application" }));
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });
});

describe("StatusBanner", () => {
  it("dismisses one banner without clearing another", async () => {
    const user = userEvent.setup();
    const onDismiss = vi.fn();
    render(<>
      <StatusBanner tone="success" message="Saved draft studio-probe, revision 1." onDismiss={onDismiss} />
      <StatusBanner tone="warning" message="EAOS.Host cannot be reached." />
    </>);
    await user.click(screen.getAllByRole("button", { name: "Dismiss message" })[0]);
    expect(onDismiss).toHaveBeenCalledTimes(1);
    expect(screen.queryByText("Saved draft studio-probe, revision 1.")).toBeNull();
    expect(screen.getByText("EAOS.Host cannot be reached.")).toBeTruthy();
  });
});
