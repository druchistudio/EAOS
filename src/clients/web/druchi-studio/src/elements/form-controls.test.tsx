import { useState } from "react";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ThemeProvider } from "@eaos/ui";
import type { TokenInputValue } from "@eaos/design-tokens";
import {
  Checkbox,
  Input,
  RadioGroup,
  Select,
  Switch,
  Textarea,
  useFormState,
  type CheckboxProps,
  type FieldBinding,
  type InputProps,
  type RadioGroupProps,
  type SelectProps,
  type SwitchProps,
  type TextareaProps
} from "@eaos/ui";

type InputValueIsString = Parameters<NonNullable<InputProps["onValueChange"]>>[0] extends string ? true : false;
type TextareaValueIsString = Parameters<NonNullable<TextareaProps["onValueChange"]>>[0] extends string ? true : false;
type SelectValueIsString = Parameters<NonNullable<SelectProps["onValueChange"]>>[0] extends string ? true : false;
type CheckboxValueIsBoolean = Parameters<NonNullable<CheckboxProps["onValueChange"]>>[0] extends boolean ? true : false;
type SwitchValueIsBoolean = Parameters<NonNullable<SwitchProps["onValueChange"]>>[0] extends boolean ? true : false;
type RadioValueIsString = Parameters<NonNullable<RadioGroupProps["onValueChange"]>>[0] extends string ? true : false;
type DateTypeRejected = "date" extends NonNullable<InputProps["type"]> ? false : true;
type MultipleSelectRejected = "multiple" extends keyof SelectProps ? false : true;

const inputValueIsString: InputValueIsString = true;
const textareaValueIsString: TextareaValueIsString = true;
const selectValueIsString: SelectValueIsString = true;
const checkboxValueIsBoolean: CheckboxValueIsBoolean = true;
const switchValueIsBoolean: SwitchValueIsBoolean = true;
const radioValueIsString: RadioValueIsString = true;
const dateTypeRejected: DateTypeRejected = true;
const multipleSelectRejected: MultipleSelectRejected = true;
void inputValueIsString;
void textareaValueIsString;
void selectValueIsString;
void checkboxValueIsBoolean;
void switchValueIsBoolean;
void radioValueIsString;
void dateTypeRejected;
void multipleSelectRejected;

const color = (value: string): TokenInputValue => ({ kind: "color", value });
const adminOverrides = {
  "color.primary": color("#2563eb"),
  "color.accent": color("#14b8a6"),
  "color.background": color("#f5f7fb"),
  "color.surface": color("#ffffff"),
  "color.focus": color("#2563eb")
};
const cmsOverrides = {
  "color.primary": color("#7c3aed"),
  "color.accent": color("#c2410c"),
  "color.background": color("#fdf4ff"),
  "color.surface": color("#fff7ed"),
  "color.focus": color("#7c3aed")
};

describe("Input", () => {
  it("keeps a controlled string value, native type, and caller class", async () => {
    const user = userEvent.setup();
    const seen: string[] = [];
    function Email() {
      const [value, setValue] = useState("");
      return (
        <>
          <label htmlFor="email">Email</label>
          <p id="email-hint">Work address</p>
          <Input
            id="email"
            type="email"
            name="email"
            required
            placeholder="ada@example.com"
            className="caller-input"
            describedBy="email-hint"
            value={value}
            onValueChange={(next) => {
              seen.push(next);
              setValue(next);
            }}
          />
        </>
      );
    }
    render(<Email />);
    const input = screen.getByLabelText("Email");
    expect(input.getAttribute("type")).toBe("email");
    expect(input.getAttribute("name")).toBe("email");
    expect((input as HTMLInputElement).required).toBe(true);
    expect(input.getAttribute("placeholder")).toBe("ada@example.com");
    expect(input.getAttribute("aria-describedby")).toBe("email-hint");
    expect(input.className).toContain("w-full");
    expect(input.className).toContain("caller-input");
    await user.type(input, "ada");
    expect((input as HTMLInputElement).value).toBe("ada");
    expect(seen.every((item) => typeof item === "string")).toBe(true);
  });

  it("leaves a number input as text and marks invalid, disabled, and pending states", async () => {
    const user = userEvent.setup();
    function Amount() {
      const [value, setValue] = useState("");
      return (
        <Input
          aria-label="Amount"
          type="number"
          disabled={value === "stop"}
          invalid={value === "0"}
          pending={value === "1"}
          value={value}
          onValueChange={setValue}
        />
      );
    }
    render(<Amount />);
    const input = screen.getByLabelText("Amount");
    await user.type(input, "12");
    expect((input as HTMLInputElement).value).toBe("12");
    expect(typeof (input as HTMLInputElement).value).toBe("string");
    render(<Input aria-label="Zero" type="number" value="0" invalid pending disabled onValueChange={() => undefined} />);
    const zero = screen.getByLabelText("Zero");
    expect(zero.getAttribute("aria-invalid")).toBe("true");
    expect(zero.getAttribute("data-invalid")).toBe("true");
    expect(zero.getAttribute("aria-busy")).toBe("true");
    expect((zero as HTMLInputElement).disabled).toBe(true);
    expect((zero as HTMLInputElement).value).toBe("0");
  });

  it("keeps rapid multi-field edits across unrelated rerenders", async () => {
    const user = userEvent.setup();
    function MultiField({ marker }: { marker: number }) {
      const form = useFormState({ initialValues: { code: "", kind: "" } });
      return (
        <>
          <span data-testid="marker">{marker}</span>
          <label htmlFor="code">Code</label>
          <Input id="code" binding={form.register("code")} />
          <label htmlFor="kind">Kind</label>
          <Select id="kind" binding={form.register("kind")}>
            <option value="">Select</option>
            <option value="open">Open</option>
            <option value="closed">Closed</option>
          </Select>
          <output data-testid="code-out">{String(form.getField("code").value)}</output>
          <output data-testid="kind-out">{String(form.getField("kind").value)}</output>
        </>
      );
    }
    const view = render(<MultiField marker={1} />);
    await user.type(screen.getByLabelText("Code"), "SKU-99");
    await user.selectOptions(screen.getByLabelText("Kind"), "open");
    view.rerender(<MultiField marker={2} />);
    expect(screen.getByTestId("marker").textContent).toBe("2");
    expect((screen.getByLabelText("Code") as HTMLInputElement).value).toBe("SKU-99");
    expect((screen.getByLabelText("Kind") as HTMLSelectElement).value).toBe("open");
    expect(screen.getByTestId("code-out").textContent).toBe("SKU-99");
    expect(screen.getByTestId("kind-out").textContent).toBe("open");
    await user.selectOptions(screen.getByLabelText("Kind"), "");
    expect((screen.getByLabelText("Kind") as HTMLSelectElement).value).toBe("");
  });

  it("binds to the form, blurs through the binding, and does not coerce the value", async () => {
    const user = userEvent.setup();
    function EmailForm() {
      const form = useFormState({
        initialValues: { email: "" },
        mode: "blur",
        fields: {
          email: {
            validate: (value) =>
              typeof value === "string" && value.length > 0
                ? []
                : [{ path: "email", code: "required", message: "Email is required." }]
          }
        }
      });
      const field = form.getField("email");
      return (
        <>
          <label htmlFor="bound-email">Bound email</label>
          <Input
            id="bound-email"
            binding={form.register("email")}
            invalid={field.issues.length > 0}
            pending={field.pending}
            describedBy="bound-email-error"
          />
          <p id="bound-email-error">{field.issues[0]?.message}</p>
        </>
      );
    }
    render(<EmailForm />);
    const input = screen.getByLabelText("Bound email");
    await user.click(input);
    await user.tab();
    expect(screen.getByText("Email is required.")).toBeTruthy();
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toBe("bound-email-error");
    await user.type(input, "ada@example.com");
    await user.tab();
    expect(screen.queryByText("Email is required.")).toBeNull();
    expect((input as HTMLInputElement).value).toBe("ada@example.com");
  });
});

describe("Textarea", () => {
  it("keeps a controlled string and native attributes", async () => {
    const user = userEvent.setup();
    function Notes() {
      const [value, setValue] = useState("");
      return (
        <Textarea
          aria-label="Notes"
          rows={4}
          cols={20}
          placeholder="Write notes"
          className="caller-notes"
          value={value}
          onValueChange={setValue}
        />
      );
    }
    render(<Notes />);
    const notes = screen.getByLabelText("Notes");
    expect(notes.getAttribute("rows")).toBe("4");
    expect(notes.getAttribute("cols")).toBe("20");
    expect(notes.getAttribute("placeholder")).toBe("Write notes");
    expect(notes.className).toContain("caller-notes");
    expect(notes.className).toContain("resize-y");
    await user.type(notes, "Hello");
    expect((notes as HTMLTextAreaElement).value).toBe("Hello");
  });

  it("disables the textarea and binds its string to the form", async () => {
    const user = userEvent.setup();
    function NotesForm() {
      const form = useFormState({ initialValues: { notes: "" } });
      const field = form.getField("notes");
      return (
        <>
          <label htmlFor="notes">Notes</label>
          <Textarea id="notes" binding={form.register("notes")} invalid describedBy="notes-error" />
          <p id="notes-error">Too short</p>
          <p>Notes value {String(field.value)}</p>
        </>
      );
    }
    const { rerender } = render(<NotesForm />);
    const notes = screen.getByLabelText("Notes");
    expect(notes.getAttribute("aria-invalid")).toBe("true");
    expect(notes.getAttribute("aria-describedby")).toBe("notes-error");
    await user.type(notes, "Ada");
    expect(screen.getByText("Notes value Ada")).toBeTruthy();
    rerender(
      <Textarea aria-label="Locked notes" value="Ada" disabled className="locked" onValueChange={() => undefined} />
    );
    expect((screen.getByLabelText("Locked notes") as HTMLTextAreaElement).disabled).toBe(true);
  });
});

describe("Select", () => {
  it("selects an option inside an optgroup and preserves the option string", async () => {
    const user = userEvent.setup();
    const seen: string[] = [];
    function Person() {
      const [value, setValue] = useState("ada");
      return (
        <Select
          aria-label="Person"
          required
          className="caller-select"
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
        >
          <optgroup label="People">
            <option value="ada">Ada</option>
          </optgroup>
          <option value="grace">Grace</option>
        </Select>
      );
    }
    render(<Person />);
    const select = screen.getByLabelText("Person");
    expect(select.querySelector("optgroup")?.getAttribute("label")).toBe("People");
    expect((select as HTMLSelectElement).required).toBe(true);
    expect(select.className).toContain("caller-select");
    await user.selectOptions(select, "grace");
    expect((select as HTMLSelectElement).value).toBe("grace");
    expect(seen).toEqual(["grace"]);
  });

  it("binds the selected string and can be disabled", async () => {
    const user = userEvent.setup();
    function PersonForm() {
      const form = useFormState({ initialValues: { person: "ada" } });
      return (
        <>
          <label htmlFor="person">Person</label>
          <Select id="person" binding={form.register("person")}>
            <option value="ada">Ada</option>
            <option value="grace">Grace</option>
          </Select>
          <output>{String(form.getField("person").value)}</output>
        </>
      );
    }
    const { rerender } = render(<PersonForm />);
    await user.selectOptions(screen.getByLabelText("Person"), "grace");
    expect(screen.getByText("grace")).toBeTruthy();
    rerender(
      <Select aria-label="Locked person" value="ada" disabled onValueChange={() => undefined}>
        <option value="ada">Ada</option>
      </Select>
    );
    expect((screen.getByLabelText("Locked person") as HTMLSelectElement).disabled).toBe(true);
  });
});

describe("Checkbox", () => {
  it("toggles a boolean and keeps an external label", async () => {
    const user = userEvent.setup();
    function Agree() {
      const [value, setValue] = useState(false);
      return (
        <>
          <label htmlFor="agree">Agree</label>
          <Checkbox id="agree" className="caller-check" value={value} onValueChange={setValue} />
        </>
      );
    }
    render(<Agree />);
    const checkbox = screen.getByLabelText("Agree");
    expect(checkbox.className).toContain("caller-check");
    expect((checkbox as HTMLInputElement).checked).toBe(false);
    await user.click(checkbox);
    expect((checkbox as HTMLInputElement).checked).toBe(true);
  });

  it("does not treat a non-boolean binding as checked and updates a boolean field", async () => {
    const user = userEvent.setup();
    const textBinding: FieldBinding = { name: "agree", value: "true", onValueChange: () => undefined, onBlur: () => undefined };
    render(<Checkbox aria-label="Text binding" binding={textBinding} />);
    expect((screen.getByLabelText("Text binding") as HTMLInputElement).checked).toBe(false);

    function AgreeForm() {
      const form = useFormState({ initialValues: { agree: false } });
      return (
        <>
          <label htmlFor="bound-agree">Bound agree</label>
          <Checkbox id="bound-agree" binding={form.register("agree")} />
          <output>{form.getField("agree").value === true ? "yes" : "no"}</output>
        </>
      );
    }
    render(<AgreeForm />);
    const checkbox = screen.getByLabelText("Bound agree");
    await user.click(checkbox);
    expect(screen.getByText("yes")).toBeTruthy();
    render(<Checkbox aria-label="Locked agree" value disabled onValueChange={() => undefined} />);
    expect((screen.getByLabelText("Locked agree") as HTMLInputElement).disabled).toBe(true);
  });
});

describe("RadioGroup", () => {
  it("selects one option, skips a disabled option, and disables the whole group", async () => {
    const user = userEvent.setup();
    const seen: string[] = [];
    function Plan({ groupDisabled = false }: { groupDisabled?: boolean }) {
      const [value, setValue] = useState("basic");
      return (
        <RadioGroup
          label="Plan"
          name="plan"
          className="caller-plan"
          describedBy="plan-hint"
          disabled={groupDisabled}
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
          options={[
            { value: "basic", label: "Basic" },
            { value: "pro", label: "Pro", disabled: true },
            { value: "team", label: "Team" }
          ]}
        />
      );
    }
    const { rerender } = render(
      <>
        <p id="plan-hint">Choose one</p>
        <Plan />
      </>
    );
    const group = screen.getByRole("group", { name: "Plan" });
    expect(group.className).toContain("caller-plan");
    expect(group.getAttribute("aria-describedby")).toBe("plan-hint");
    expect((screen.getByRole("radio", { name: "Basic" }) as HTMLInputElement).checked).toBe(true);
    expect((screen.getByRole("radio", { name: "Pro" }) as HTMLInputElement).disabled).toBe(true);
    await user.click(screen.getByRole("radio", { name: "Team" }));
    expect(seen).toContain("team");
    expect((screen.getByRole("radio", { name: "Team" }) as HTMLInputElement).checked).toBe(true);
    rerender(
      <>
        <p id="plan-hint">Choose one</p>
        <Plan groupDisabled />
      </>
    );
    expect((screen.getByRole("radio", { name: "Basic" }) as HTMLInputElement).disabled).toBe(true);
    expect((screen.getByRole("radio", { name: "Team" }) as HTMLInputElement).disabled).toBe(true);

    function Keys() {
      const [value, setValue] = useState("basic");
      return (
        <RadioGroup
          label="Keys"
          name="keys"
          value={value}
          onValueChange={setValue}
          options={[
            { value: "basic", label: "Basic key" },
            { value: "team", label: "Team key" }
          ]}
        />
      );
    }
    rerender(<Keys />);
    const cssGlobal = globalThis as { CSS?: { escape?: (value: string) => string } };
    if (typeof cssGlobal.CSS?.escape !== "function") {
      cssGlobal.CSS = { ...cssGlobal.CSS, escape: (value: string) => value };
    }
    const basic = screen.getByRole("radio", { name: "Basic key" }) as HTMLInputElement;
    const team = screen.getByRole("radio", { name: "Team key" }) as HTMLInputElement;
    expect(basic.type).toBe("radio");
    expect(basic.getAttribute("name")).toBe(team.getAttribute("name"));
    await user.click(basic);
    await user.keyboard("{ArrowDown}");
    expect(team.checked).toBe(true);
  });

  it("binds the selected string to the form", async () => {
    const user = userEvent.setup();
    function PlanForm() {
      const form = useFormState({ initialValues: { plan: "basic" } });
      return (
        <>
          <RadioGroup label="Bound plan" binding={form.register("plan")} options={[
            { value: "basic", label: "Basic" },
            { value: "team", label: "Team" }
          ]} />
          <output>{String(form.getField("plan").value)}</output>
        </>
      );
    }
    render(<PlanForm />);
    await user.click(screen.getByRole("radio", { name: "Team" }));
    expect(screen.getByText("team")).toBeTruthy();
  });
});

describe("Switch", () => {
  it("toggles with click and space and exposes switch state", async () => {
    const user = userEvent.setup();
    function Alerts() {
      const [value, setValue] = useState(false);
      return (
        <>
          <label htmlFor="alerts">Alerts</label>
          <Switch id="alerts" className="caller-switch" value={value} onValueChange={setValue} />
        </>
      );
    }
    render(<Alerts />);
    const toggle = screen.getByRole("switch", { name: "Alerts" });
    expect(toggle.getAttribute("aria-checked")).toBe("false");
    expect(toggle.className).toContain("caller-switch");
    await user.click(toggle);
    expect(toggle.getAttribute("aria-checked")).toBe("true");
    await user.keyboard("[Space]");
    expect(toggle.getAttribute("aria-checked")).toBe("false");
    expect((toggle as HTMLInputElement).disabled).toBe(false);
  });

  it("binds a boolean and stays disabled when requested", async () => {
    const user = userEvent.setup();
    function AlertsForm() {
      const form = useFormState({ initialValues: { alerts: false } });
      return (
        <>
          <label htmlFor="bound-alerts">Bound alerts</label>
          <Switch id="bound-alerts" binding={form.register("alerts")} />
          <output>{form.getField("alerts").value === true ? "on" : "off"}</output>
        </>
      );
    }
    const view = render(<AlertsForm />);
    await user.click(screen.getByRole("switch", { name: "Bound alerts" }));
    expect(screen.getByText("on")).toBeTruthy();
    view.rerender(<Switch aria-label="Locked alerts" value disabled onValueChange={() => undefined} />);
    const locked = screen.getByRole("switch", { name: "Locked alerts" });
    expect((locked as HTMLInputElement).disabled).toBe(true);
    expect(locked.getAttribute("aria-checked")).toBe("true");
  });
});

describe("form control themes", () => {
  it("renders the same input inside separate admin and cms themes", () => {
    render(
      <>
        <ThemeProvider context="admin" contextOverrides={adminOverrides}>
          <Input aria-label="Admin email" value="admin" onValueChange={() => undefined} />
        </ThemeProvider>
        <ThemeProvider context="cms" contextOverrides={cmsOverrides}>
          <Input aria-label="CMS email" value="cms" onValueChange={() => undefined} />
        </ThemeProvider>
      </>
    );
    const admin = document.querySelector('[data-theme="admin"]');
    const cms = document.querySelector('[data-theme="cms"]');
    expect(admin?.querySelector("input")?.getAttribute("aria-label")).toBe("Admin email");
    expect(cms?.querySelector("input")?.getAttribute("aria-label")).toBe("CMS email");
    expect(admin?.querySelector("input")?.className).toContain("border-solid");
    expect(cms?.querySelector("input")?.className).toContain("focus-visible:border-[var(--color-focus");
    expect(cms?.querySelector("input")?.className).not.toContain("focus-visible:ring-2");
    expect(admin).not.toBe(cms);
  });
});
