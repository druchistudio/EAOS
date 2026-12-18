import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import source from "./FormsPreview.tsx?raw";
import FormsPreview from "./FormsPreview";

function themeRoot(context: "admin" | "cms"): HTMLElement {
  const root = document.querySelector(`[data-theme="${context}"]`);
  if (!(root instanceof HTMLElement)) throw new Error(`Missing ${context} theme root`);
  return root;
}

function file(name: string): File {
  return new File(["hello"], name, { type: "text/plain", lastModified: 1_700_000_000_000 });
}

describe("Forms preview", () => {
  it("renders the same public form demo in separate admin and cms themes", () => {
    render(<FormsPreview />);
    expect(source.includes('from "@eaos/ui"')).toBe(true);
    expect(source.includes("shared/frontend/ui/src")).toBe(false);
    expect(screen.getByRole("heading", { name: "Forms Preview" })).toBeTruthy();

    const admin = themeRoot("admin");
    const cms = themeRoot("cms");
    expect(admin.contains(cms)).toBe(false);
    expect(within(admin).getByRole("heading", { name: "Admin theme" })).toBeTruthy();
    expect(within(cms).getByRole("heading", { name: "CMS theme" })).toBeTruthy();
    expect(admin.style.getPropertyValue("--color-primary").trim()).toBe("#2563eb");
    expect(admin.style.getPropertyValue("--color-background").trim()).toBe("#f5f7fb");
    expect(cms.style.getPropertyValue("--color-primary").trim()).toBe("#7c3aed");
    expect(cms.style.getPropertyValue("--color-background").trim()).toBe("#fdf4ff");
    expect(within(admin).getByText("Primary #2563eb")).toBeTruthy();
    expect(within(cms).getByText("Primary #7c3aed")).toBeTruthy();

    for (const root of [admin, cms]) {
      const name = within(root).getByRole("textbox", { name: /Given name/ });
      expect(name.className).toContain("focus-visible:border-[var(--color-focus");
      expect(name.className).not.toContain("focus-visible:ring-2");
      expect(name.className).toContain("aria-invalid:border");
      expect((name as HTMLInputElement).required).toBe(true);
      expect((within(root).getByLabelText("Locked reference") as HTMLInputElement).disabled).toBe(true);
      expect(within(root).getByText("Given name is clean and untouched.")).toBeTruthy();
    }
  });

  it("edits basic controls and shows synchronous validation", async () => {
    const user = userEvent.setup();
    render(<FormsPreview />);
    const admin = themeRoot("admin");
    const name = within(admin).getByRole("textbox", { name: /Given name/ }) as HTMLInputElement;
    await user.type(name, "A");
    fireEvent.blur(name);
    expect(name.value).toBe("A");
    expect(within(admin).getByText("Use at least 2 characters.")).toBeTruthy();
    expect(name.getAttribute("aria-invalid")).toBe("true");
    expect(within(admin).getByText("Given name is dirty and touched.")).toBeTruthy();
    await user.type(name, "da");
    expect(name.value).toBe("Ada");
    expect(within(admin).queryByText("Use at least 2 characters.")).toBeNull();

    const notes = within(admin).getByRole("textbox", { name: "Notes" }) as HTMLTextAreaElement;
    await user.type(notes, "Hello");
    expect(notes.value).toBe("Hello");
    await user.selectOptions(within(admin).getByRole("combobox", { name: "Role" }), "editor");
    expect((within(admin).getByRole("combobox", { name: "Role" }) as HTMLSelectElement).value).toBe("editor");
    await user.click(within(admin).getByRole("checkbox", { name: "Agree" }));
    expect((within(admin).getByRole("checkbox", { name: "Agree" }) as HTMLInputElement).checked).toBe(true);
    await user.click(within(admin).getByRole("radio", { name: "Team" }));
    expect((within(admin).getByRole("radio", { name: "Team" }) as HTMLInputElement).checked).toBe(true);
    await user.click(within(admin).getByRole("switch", { name: "Alerts" }));
    expect(within(admin).getByRole("switch", { name: "Alerts" }).getAttribute("aria-checked")).toBe("true");
  });

  it("runs async validation, blocks invalid submits, reports success and failure, and resets", async () => {
    const user = userEvent.setup();
    render(<FormsPreview />);
    const admin = themeRoot("admin");
    const email = within(admin).getByRole("textbox", { name: /Email address/ }) as HTMLInputElement;
    const code = within(admin).getByRole("textbox", { name: "Access code" }) as HTMLInputElement;

    await user.click(within(admin).getByRole("button", { name: "Submit validation" }));
    expect(await within(admin).findByText("Validation result: Submission blocked")).toBeTruthy();
    expect(within(admin).getByText("Email is required.")).toBeTruthy();
    expect(within(admin).getByText("Use an eaos.test address.")).toBeTruthy();

    await user.type(email, "ada");
    expect(within(admin).getByText("Enter an email address.")).toBeTruthy();
    fireEvent.change(code, { target: { value: "nope" } });
    expect(code.getAttribute("data-pending")).toBe("true");
    expect(within(admin).getByText("Checking code")).toBeTruthy();
    expect(await within(admin).findByText("Code idle")).toBeTruthy();
    expect(within(admin).getByText("Enter ready.")).toBeTruthy();
    expect(code.getAttribute("data-pending")).toBeNull();

    fireEvent.change(code, { target: { value: "ready" } });
    expect(within(admin).getByText("Checking code")).toBeTruthy();
    expect(await within(admin).findByText("Code idle")).toBeTruthy();
    expect(within(admin).queryByText("Enter ready.")).toBeNull();

    await user.clear(email);
    await user.type(email, "ada@other.test");
    await user.click(within(admin).getByRole("button", { name: "Submit validation" }));
    expect(await within(admin).findByText("Validation result: Submission blocked")).toBeTruthy();
    expect(within(admin).getByText("Use an eaos.test address.")).toBeTruthy();

    await user.clear(email);
    await user.type(email, "ada@eaos.test");
    await user.click(within(admin).getByRole("button", { name: "Submit validation" }));
    expect(await within(admin).findByText("Validation result: Submitted ada@eaos.test")).toBeTruthy();

    await user.clear(email);
    await user.type(email, "fail@eaos.test");
    await user.click(within(admin).getByRole("button", { name: "Submit validation" }));
    expect(await within(admin).findByText("Validation result: Submission failed: Demo submit rejected")).toBeTruthy();

    await user.click(within(admin).getByRole("button", { name: "Reset validation" }));
    expect(email.value).toBe("");
    expect(code.value).toBe("");
    expect(within(admin).getByText("Validation result: Not submitted")).toBeTruthy();
  });

  it("adds, removes, and reorders field-array items", async () => {
    const user = userEvent.setup();
    render(<FormsPreview />);
    const admin = themeRoot("admin");
    const values = () =>
      within(admin)
        .getAllByRole("textbox", { name: /Person/ })
        .map((input) => (input as HTMLInputElement).value);
    expect(values()).toEqual(["Ada", "Grace"]);
    await user.click(within(admin).getByRole("button", { name: "Move person 2 up" }));
    expect(values()).toEqual(["Grace", "Ada"]);
    await user.click(within(admin).getByRole("button", { name: "Add person" }));
    expect(values()).toEqual(["Grace", "Ada", ""]);
    await user.click(within(admin).getByRole("button", { name: "Remove person 3" }));
    expect(values()).toEqual(["Grace", "Ada"]);
  });

  it("blocks wizard navigation until the step is valid and then shows the entered value", async () => {
    const user = userEvent.setup();
    render(<FormsPreview />);
    const admin = themeRoot("admin");
    await user.click(within(admin).getByRole("button", { name: "Next" }));
    expect(await within(admin).findByText("Invalid")).toBeTruthy();
    expect(within(admin).getByRole("heading", { name: "Account" })).toBeTruthy();
    expect(within(admin).getByText("Account email is required.")).toBeTruthy();
    await user.type(within(admin).getByRole("textbox", { name: /Account email/ }), "ada@eaos.test");
    await user.click(within(admin).getByRole("button", { name: "Next" }));
    expect(await within(admin).findByRole("heading", { name: "Review" })).toBeTruthy();
    expect(within(admin).getByText("Review ada@eaos.test")).toBeTruthy();
  });

  it("updates date and time values and shows a reversed range", () => {
    render(<FormsPreview />);
    const admin = themeRoot("admin");
    const day = within(admin).getByLabelText("Start date") as HTMLInputElement;
    const opens = within(admin).getByLabelText("Opens at") as HTMLInputElement;
    const arrival = within(admin).getByLabelText("Arrival") as HTMLInputElement;
    const departure = within(admin).getByLabelText("Departure") as HTMLInputElement;
    fireEvent.change(day, { target: { value: "2026-06-15" } });
    fireEvent.change(opens, { target: { value: "10:15" } });
    expect(day.value).toBe("2026-06-15");
    expect(opens.value).toBe("10:15");
    fireEvent.change(arrival, { target: { value: "2026-12-02" } });
    expect(arrival.getAttribute("aria-invalid")).toBeNull();
    expect(within(admin).getByText("Range incomplete")).toBeTruthy();
    fireEvent.change(departure, { target: { value: "2026-12-01" } });
    expect(arrival.value).toBe("2026-12-02");
    expect(departure.value).toBe("2026-12-01");
    expect(arrival.getAttribute("aria-invalid")).toBe("true");
    expect(departure.getAttribute("aria-invalid")).toBe("true");
    expect(within(admin).getByText("Start is after the end.")).toBeTruthy();
    expect(within(admin).getByText("Range order reversed")).toBeTruthy();
  });

  it("selects, removes, and clears files", async () => {
    const user = userEvent.setup();
    render(<FormsPreview />);
    const admin = themeRoot("admin");
    const attachment = within(admin).getByLabelText(/Attachment/) as HTMLInputElement;
    const documents = within(admin).getByLabelText("Documents") as HTMLInputElement;
    await user.click(within(admin).getByRole("button", { name: "Save files" }));
    expect(await within(admin).findByText("File result: File save blocked")).toBeTruthy();
    expect(within(admin).getByText("Choose a file.")).toBeTruthy();

    await user.upload(attachment, file("attachment.txt"));
    expect(within(admin).getByText("attachment.txt")).toBeTruthy();
    expect(attachment.value).toBe("");
    await user.click(within(admin).getByRole("button", { name: "Save files" }));
    expect(await within(admin).findByText("File result: Saved attachment.txt")).toBeTruthy();
    await user.click(within(admin).getByRole("button", { name: "Clear selection" }));
    expect(within(admin).getAllByText("No file selected").length).toBeGreaterThan(0);

    await user.upload(documents, [file("alpha.txt"), file("beta.txt")]);
    expect(within(admin).getByText("alpha.txt")).toBeTruthy();
    expect(within(admin).getByText("beta.txt")).toBeTruthy();
    await user.click(within(admin).getByRole("button", { name: "Remove alpha.txt" }));
    expect(within(admin).queryByText("alpha.txt")).toBeNull();
    expect(within(admin).getByText("beta.txt")).toBeTruthy();
    await user.click(within(admin).getByRole("button", { name: "Clear selection" }));
    expect(within(admin).queryByText("beta.txt")).toBeNull();
  });

  it("keeps the same control behavior in the cms theme", async () => {
    const user = userEvent.setup();
    render(<FormsPreview />);
    const cms = themeRoot("cms");
    const name = within(cms).getByRole("textbox", { name: /Given name/ }) as HTMLInputElement;
    await user.type(name, "Ada");
    expect(name.value).toBe("Ada");
    expect(name.className).toContain("focus-visible:border-[var(--color-focus");
    expect(name.className).not.toContain("focus-visible:ring-2");
    expect(cms.style.getPropertyValue("--color-focus").trim()).toBe("#7c3aed");
    expect(themeRoot("admin").style.getPropertyValue("--color-focus").trim()).toBe("#2563eb");
  });
});
