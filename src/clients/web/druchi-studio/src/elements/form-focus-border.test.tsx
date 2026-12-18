import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import {
  Checkbox,
  DatePicker,
  DateRangePicker,
  FileUpload,
  Input,
  RadioGroup,
  Select,
  Switch,
  Textarea,
  TimePicker
} from "@eaos/ui";

function readFormControlSource(): string {
  const candidates = [
    resolve(process.cwd(), "../../../shared/frontend/ui/src/form-control.ts"),
    resolve(process.cwd(), "src/shared/frontend/ui/src/form-control.ts")
  ];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error("Missing form-control.ts");
  return readFileSync(found, "utf8");
}

const formControlSource = readFormControlSource();
const textControl = formControlSource.match(/export const textControlClass\s*=\s*"([^"]+)"/)?.[1] ?? "";

describe("shared form focus border (2px visible focus)", () => {
  it("uses a 2px focus border on both focus and focus-visible without a ring", () => {
    expect(textControl.length).toBeGreaterThan(0);
    expect(textControl).toContain("focus:border-2");
    expect(textControl).toContain("focus:border-[var(--color-focus,#2563eb)]");
    expect(textControl).toContain("focus-visible:border-2");
    expect(textControl).toContain("focus-visible:border-[var(--color-focus,#2563eb)]");
    expect(textControl).toContain("focus:px-[11px]");
    expect(textControl).toContain("focus:py-[7px]");
    expect(textControl).not.toContain("focus:ring-2");
    expect(textControl).not.toContain("focus-visible:ring-2");
    expect(textControl).not.toContain("focus-visible:ring-offset-2");
    // Inline borderWidth would lock thickness at 1px and defeat focus:border-2.
    expect(formControlSource).not.toMatch(/controlSurfaceStyle[\s\S]*borderWidth:\s*"1px"/);
    const choiceControl = formControlSource.match(/export const choiceControlClass\s*=\s*"([^"]+)"/)?.[1] ?? "";
    const switchControl = formControlSource.match(/export const switchControlClass\s*=\s*"([^"]+)"/)?.[1] ?? "";
    expect(choiceControl).toContain("focus-visible:ring-2");
    expect(switchControl).toContain("focus-visible:ring-2");
  });

  it("keeps error and success borders authoritative at 2px while focused", () => {
    expect(textControl).toContain("aria-invalid:focus:border-2");
    expect(textControl).toContain("aria-invalid:focus:border-[var(--color-danger,#dc2626)]");
    expect(textControl).toContain("aria-invalid:focus-visible:border-2");
    expect(textControl).toContain("aria-invalid:focus-visible:border-[var(--color-danger,#dc2626)]");
    expect(textControl).toContain("data-[success=true]:focus:border-2");
    expect(textControl).toContain("data-[success=true]:focus:border-[var(--color-success,#117335)]");
    expect(textControl).toContain("disabled:focus:border");
    expect(textControl).toContain("disabled:focus:border-[var(--color-muted-foreground,#334155)]");
  });

  it("Input, Textarea, Select, DatePicker, TimePicker, DateRangePicker and FileUpload share the 2px focus class", () => {
    render(
      <>
        <Input aria-label="Name" value="" onValueChange={() => undefined} />
        <Textarea aria-label="Notes" value="" onValueChange={() => undefined} />
        <Select aria-label="Plan" value="" onValueChange={() => undefined}>
          <option value="">Choose</option>
          <option value="a">A</option>
        </Select>
        <DatePicker aria-label="Start" value="" onValueChange={() => undefined} />
        <TimePicker aria-label="At" value="" onValueChange={() => undefined} />
        <DateRangePicker
          startLabel="Arrival"
          endLabel="Departure"
          value={{ start: "", end: "" }}
          onValueChange={() => undefined}
        />
        <FileUpload aria-label="Attachment" value={null} onValueChange={() => undefined} />
      </>
    );
    for (const name of ["Name", "Notes", "Plan", "Start", "At"]) {
      const control = screen.getByLabelText(name);
      expect(control.className, name).toContain("focus:border-2");
      expect(control.className, name).toContain("focus:border-[var(--color-focus");
      expect(control.className, name).toContain("focus-visible:border-2");
      expect(control.className, name).not.toContain("focus-visible:ring-2");
      expect(control.style.borderWidth, name).toBe("");
      expect(control.style.borderStyle).toBe("solid");
      expect(control.style.minHeight, name).toBe(name === "Notes" ? "72px" : "36px");
    }
    const arrival = screen.getByLabelText("Arrival");
    const departure = screen.getByLabelText("Departure");
    for (const control of [arrival, departure]) {
      expect(control.className).toContain("focus:border-2");
      expect(control.className).not.toContain("focus-visible:ring-2");
    }
    const attachment = screen.getByLabelText("Attachment");
    expect(attachment.className).toContain("focus:border-2");
    expect(attachment.className).not.toContain("focus-visible:ring-2");
  });

  it("applies focus classes on pointer focus without introducing a ring", async () => {
    const user = userEvent.setup();
    render(<Input aria-label="Email" value="" onValueChange={() => undefined} />);
    const input = screen.getByRole("textbox", { name: "Email" });
    await user.click(input);
    expect(document.activeElement).toBe(input);
    expect(input.className).toContain("focus:border-2");
    expect(input.className).toContain("focus:border-[var(--color-focus");
    expect(input.className).not.toContain("focus-visible:ring-2");
  });

  it("keeps the error border authoritative when an invalid field is focused", async () => {
    const user = userEvent.setup();
    render(<Input aria-label="Email" value="" onValueChange={() => undefined} invalid />);
    const input = screen.getByRole("textbox", { name: "Email" });
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.className).toContain("aria-invalid:border-[var(--color-danger");
    expect(input.className).toContain("aria-invalid:focus:border-2");
    expect(input.className).toContain("aria-invalid:focus:border-[var(--color-danger");
    await user.click(input);
    expect(document.activeElement).toBe(input);
    expect(input.className).not.toContain("focus-visible:ring-2");
  });

  it("preserves success focus border precedence classes", () => {
    render(<Input aria-label="Code" value="ok" onValueChange={() => undefined} success />);
    const input = screen.getByRole("textbox", { name: "Code" });
    expect(input.getAttribute("data-success")).toBe("true");
    expect(input.className).toContain("data-[success=true]:border-[var(--color-success");
    expect(input.className).toContain("data-[success=true]:focus:border-2");
    expect(input.className).toContain("data-[success=true]:focus:border-[var(--color-success");
  });

  it("preserves disabled and read-only appearance classes", () => {
    render(
      <>
        <Input aria-label="Locked" value="x" disabled onValueChange={() => undefined} />
        <Input aria-label="Frozen" value="y" readOnly onValueChange={() => undefined} />
      </>
    );
    const locked = screen.getByRole("textbox", { name: "Locked" }) as HTMLInputElement;
    const frozen = screen.getByRole("textbox", { name: "Frozen" }) as HTMLInputElement;
    expect(locked.disabled).toBe(true);
    expect(locked.className).toContain("disabled:cursor-not-allowed");
    expect(locked.className).toContain("disabled:focus:border-[var(--color-muted-foreground");
    expect(locked.className).toContain("disabled:focus:px-3");
    expect(frozen.readOnly).toBe(true);
    expect(frozen.className).toContain("read-only:bg-[var(--color-secondary");
  });

  it("preserves accessible ring focus for checkbox, radio and switch", () => {
    render(
      <>
        <label>
          Agree
          <Checkbox value={false} onValueChange={() => undefined} />
        </label>
        <RadioGroup
          label="Tier"
          name="tier"
          value="a"
          onValueChange={() => undefined}
          options={[{ value: "a", label: "Basic" }]}
        />
        <label>
          On
          <Switch value={false} onValueChange={() => undefined} />
        </label>
      </>
    );
    expect(screen.getByRole("checkbox", { name: /Agree/ }).className).toContain("focus-visible:ring-2");
    expect(screen.getByRole("radio", { name: "Basic" }).className).toContain("focus-visible:ring-2");
    expect(screen.getByRole("switch", { name: /On/ }).className).toContain("focus-visible:ring-2");
  });

  it("keeps keyboard focus visible on a text input without introducing a ring class", async () => {
    const user = userEvent.setup();
    render(<Input aria-label="Title" value="" onValueChange={() => undefined} />);
    await user.tab();
    const input = screen.getByRole("textbox", { name: "Title" });
    expect(document.activeElement).toBe(input);
    expect(input.className).toContain("focus-visible:border-2");
    expect(input.className).toContain("focus-visible:border-[var(--color-focus");
    expect(input.className).not.toContain("focus-visible:ring-2");
  });
});
