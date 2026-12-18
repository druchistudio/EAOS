import { useState } from "react";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ThemeProvider } from "@eaos/ui";
import type { TokenInputValue } from "@eaos/design-tokens";
import {
  Checkbox,
  Description,
  ErrorMessage,
  FormField,
  Input,
  Label,
  RadioGroup,
  RequiredIndicator,
  Select,
  Switch,
  Textarea,
  useFormState,
  type ErrorMessageContent,
  type FieldIssue
} from "@eaos/ui";

type StringAccepted = string extends ErrorMessageContent ? true : false;
type IssueAccepted = FieldIssue extends ErrorMessageContent ? true : false;
type PlainRejected = { message: string } extends ErrorMessageContent ? false : true;
const stringAccepted: StringAccepted = true;
const issueAccepted: IssueAccepted = true;
const plainRejected: PlainRejected = true;
void stringAccepted;
void issueAccepted;
void plainRejected;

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

describe("Label", () => {
  it("associates htmlFor, shows required, and keeps the caller class", async () => {
    const user = userEvent.setup();
    render(
      <>
        <Label htmlFor="title" className="caller-label" required>
          Title
        </Label>
        <Input id="title" value="" onValueChange={() => undefined} />
      </>
    );
    const label = document.querySelector("label");
    const input = screen.getByRole("textbox", { name: /Title/ });
    expect(label?.getAttribute("for")).toBe("title");
    expect(label?.tagName).toBe("LABEL");
    expect(label?.getAttribute("data-required")).toBe("true");
    expect(label?.className).toContain("caller-label");
    expect(label?.className).toContain("text-inherit");
    expect(input.id).toBe("title");
    await user.click(label as HTMLLabelElement);
    expect(document.activeElement).toBe(input);
  });

  it("presents disabled without removing the label association", () => {
    render(
      <>
        <Label htmlFor="locked" disabled>
          Locked
        </Label>
        <Input id="locked" value="Ada" disabled onValueChange={() => undefined} />
      </>
    );
    const label = document.querySelector("label");
    const input = screen.getByRole("textbox", { name: "Locked" }) as HTMLInputElement;
    expect(label?.getAttribute("for")).toBe("locked");
    expect(label?.getAttribute("data-disabled")).toBe("true");
    expect(label?.className).toContain("cursor-not-allowed");
    expect(input.disabled).toBe(true);
  });
});

describe("Description", () => {
  it("keeps a stable id, caller class, and control association", () => {
    render(
      <>
        <label htmlFor="city">City</label>
        <Input id="city" describedBy="city-hint" value="" onValueChange={() => undefined} />
        <Description id="city-hint" className="caller-hint">
          Used for shipping
        </Description>
      </>
    );
    const hint = document.getElementById("city-hint");
    expect(hint?.tagName).toBe("P");
    expect(hint?.textContent).toBe("Used for shipping");
    expect(hint?.className).toContain("caller-hint");
    expect(screen.getByLabelText("City").getAttribute("aria-describedby")).toBe("city-hint");
  });
});

describe("ErrorMessage", () => {
  it("renders one issue and several issues in the supplied order", () => {
    const issue: FieldIssue = { path: "email", code: "required", message: "Email is required." };
    const snapshot = JSON.stringify(issue);
    const { rerender } = render(<ErrorMessage id="email-error" className="caller-error" errors={issue} />);
    const region = document.getElementById("email-error");
    expect(JSON.stringify(issue)).toBe(snapshot);
    expect(region?.getAttribute("aria-live")).toBe("polite");
    expect(region?.getAttribute("aria-atomic")).toBe("true");
    expect(region?.getAttribute("role")).toBeNull();
    expect(region?.className).toContain("caller-error");
    expect(region?.className).toContain("outline");
    expect(region?.textContent).toContain("Error:");
    expect(region?.textContent).toContain("Email is required.");

    rerender(
      <ErrorMessage
        id="email-error"
        errors={[
          issue,
          { path: "email", code: "format", message: "Email is not valid." }
        ]}
      />
    );
    expect(screen.getAllByRole("listitem").map((item) => item.textContent)).toEqual([
      "Email is required.",
      "Email is not valid."
    ]);
  });

  it("renders nothing and announces nothing when there is no message", () => {
    render(<ErrorMessage id="empty-error" errors={[]} />);
    expect(document.getElementById("empty-error")).toBeNull();
  });
});

describe("RequiredIndicator", () => {
  it("shows a mark and a text alternative without a color cue", () => {
    render(<RequiredIndicator className="caller-required" />);
    const mark = screen.getByText("*");
    const root = mark.parentElement;
    expect(mark.getAttribute("aria-hidden")).toBe("true");
    expect(screen.getByText("required")).toBeTruthy();
    expect(root?.className).toContain("caller-required");
    expect(root?.className).not.toMatch(/#[0-9a-f]{3,8}|text-red|text-destructive/i);
    expect(mark.getAttribute("style")).toBeNull();
  });
});

describe("FormField", () => {
  it("connects the label, description, error, and required state to the input", () => {
    render(
      <FormField id="email" label="Email" description="Work address" error="Email is required." required className="caller-field">
        <Input describedBy="email-hint email-error" aria-describedby="email-hint extra" value="" onValueChange={() => undefined} />
      </FormField>
    );
    const input = screen.getByRole("textbox", { name: /Email/ }) as HTMLInputElement;
    const field = document.querySelector("label")?.parentElement;
    expect(input.id).toBe("email");
    expect(document.querySelector("label")?.getAttribute("for")).toBe("email");
    expect(input.required).toBe(true);
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toBe("email-hint email-error email-description extra");
    expect(document.getElementById("email-description")?.textContent).toBe("Work address");
    expect(document.getElementById("email-error")?.textContent).toContain("Email is required.");
    expect(field?.className).toContain("caller-field");
    expect(field?.className).toContain("grid");
    expect(field?.className).toContain("gap-1");
  });

  it("omits the description and error when the caller does not supply them", () => {
    render(
      <FormField id="nick" label="Nickname">
        <Input id="custom-nick" value="" onValueChange={() => undefined} />
      </FormField>
    );
    const input = screen.getByRole("textbox", { name: "Nickname" });
    expect(input.id).toBe("custom-nick");
    expect(document.querySelector("label")?.getAttribute("for")).toBe("custom-nick");
    expect(input.getAttribute("aria-describedby")).toBeNull();
    expect(input.getAttribute("aria-invalid")).toBeNull();
    expect((input as HTMLInputElement).required).toBe(false);
    expect(document.getElementById("nick-description")).toBeNull();
    expect(document.getElementById("nick-error")).toBeNull();
  });

  it("lets a render prop apply the field id and keep a caller aria-describedby", () => {
    render(
      <FormField id="note" label="Note" description="Short">
        {(field) => (
          <Input id={field.id} describedBy={field.describedBy} aria-describedby="caller-note" value="" onValueChange={() => undefined} />
        )}
      </FormField>
    );
    const input = screen.getByRole("textbox", { name: "Note" });
    expect(input.id).toBe("note");
    expect(document.querySelector("label")?.getAttribute("for")).toBe("note");
    expect(input.getAttribute("aria-describedby")).toBe("note-description caller-note");
  });

  it("leaves an error in place while the input value changes", async () => {
    const user = userEvent.setup();
    function NameField() {
      const [value, setValue] = useState("");
      return (
        <FormField id="name" label="Name" error="Name is required.">
          <Input value={value} onValueChange={setValue} />
        </FormField>
      );
    }
    render(<NameField />);
    const region = document.getElementById("name-error");
    const before = region?.textContent;
    await user.type(screen.getByRole("textbox", { name: "Name" }), "A");
    expect(document.getElementById("name-error")?.textContent).toBe(before);
    expect(document.getElementById("name-error")?.getAttribute("aria-live")).toBe("polite");
  });

  it("disables the label and the control together", () => {
    render(
      <FormField id="nick" label="Nickname" disabled>
        <Input value="Ada" onValueChange={() => undefined} />
      </FormField>
    );
    const input = screen.getByRole("textbox", { name: "Nickname" }) as HTMLInputElement;
    expect(input.disabled).toBe(true);
    expect(document.querySelector("label")?.getAttribute("data-disabled")).toBe("true");
  });
});

describe("Form presentation with controls", () => {
  it("composes a textarea and keeps its native rows", () => {
    render(
      <FormField id="notes" label="Notes" description="Visible to editors">
        <Textarea rows={4} value="" onValueChange={() => undefined} />
      </FormField>
    );
    const notes = screen.getByRole("textbox", { name: "Notes" }) as HTMLTextAreaElement;
    expect(notes.tagName).toBe("TEXTAREA");
    expect(notes.getAttribute("rows")).toBe("4");
    expect(notes.getAttribute("aria-describedby")).toBe("notes-description");
  });

  it("composes a select", () => {
    render(
      <FormField id="person" label="Person" description="Directory" required>
        <Select value="ada" onValueChange={() => undefined}>
          <option value="ada">Ada</option>
        </Select>
      </FormField>
    );
    const person = screen.getByRole("combobox", { name: /Person/ }) as HTMLSelectElement;
    expect(person.id).toBe("person");
    expect(person.required).toBe(true);
    expect(person.value).toBe("ada");
    expect(person.getAttribute("aria-describedby")).toBe("person-description");
  });

  it("composes a checkbox and toggles it from the label", async () => {
    const user = userEvent.setup();
    function Agree() {
      const [value, setValue] = useState(false);
      return (
        <FormField id="agree" label="Agree" required>
          <Checkbox value={value} onValueChange={setValue} />
        </FormField>
      );
    }
    render(<Agree />);
    const box = screen.getByRole("checkbox", { name: /Agree/ }) as HTMLInputElement;
    expect(box.id).toBe("agree");
    expect(box.required).toBe(true);
    expect(box.checked).toBe(false);
    await user.click(document.querySelector("label") as HTMLLabelElement);
    expect(box.checked).toBe(true);
  });

  it("composes a radio group without a second label", () => {
    render(
      <FormField id="plan" description="Choose one" error="Choose a plan" required invalid>
        <RadioGroup
          label="Plan"
          name="plan"
          value="basic"
          onValueChange={() => undefined}
          options={[
            { value: "basic", label: "Basic" },
            { value: "team", label: "Team" }
          ]}
        />
      </FormField>
    );
    const group = screen.getByRole("group", { name: "Plan" });
    const basic = screen.getByRole("radio", { name: "Basic" }) as HTMLInputElement;
    expect(document.querySelectorAll("label[for='plan']").length).toBe(0);
    expect(group.id).toBe("plan");
    expect(group.getAttribute("aria-invalid")).toBe("true");
    expect(group.getAttribute("aria-describedby")).toBe("plan-description plan-error");
    expect(basic.required).toBe(true);
    expect(basic.getAttribute("aria-describedby")).toContain("plan-description");
    expect(basic.getAttribute("aria-describedby")).toContain("plan-error");
    expect(screen.getByText("required")).toBeTruthy();
    expect(screen.getAllByText("Plan").length).toBe(1);
  });

  it("composes a switch", () => {
    render(
      <FormField id="alerts" label="Alerts" description="Product news">
        <Switch value={true} onValueChange={() => undefined} />
      </FormField>
    );
    const alerts = screen.getByRole("switch", { name: "Alerts" });
    expect(alerts.id).toBe("alerts");
    expect(alerts.getAttribute("aria-checked")).toBe("true");
    expect(alerts.getAttribute("aria-describedby")).toBe("alerts-description");
  });

  it("shows field issues from useFormState without owning the value", async () => {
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
        <FormField id="email" label="Email" description="Work address" error={field.issues} required>
          <Input binding={form.register("email")} />
        </FormField>
      );
    }
    render(<EmailForm />);
    const input = screen.getByRole("textbox", { name: /Email/ });
    expect(document.getElementById("email-error")).toBeNull();
    await user.click(input);
    await user.tab();
    expect(document.getElementById("email-error")?.textContent).toContain("Email is required.");
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toBe("email-description email-error");
    await user.type(input, "a");
    expect(document.getElementById("email-error")).toBeNull();
    expect((input as HTMLInputElement).value).toBe("a");
  });

  it("renders the same field in separate admin and cms themes", () => {
    render(
      <>
        <ThemeProvider context="admin" contextOverrides={adminOverrides}>
          <FormField id="admin-name" label="Admin name" description="Admin help" error="Admin problem">
            <Input value="a" onValueChange={() => undefined} />
          </FormField>
        </ThemeProvider>
        <ThemeProvider context="cms" contextOverrides={cmsOverrides}>
          <FormField id="cms-name" label="CMS name" description="CMS help" error="CMS problem">
            <Input value="c" onValueChange={() => undefined} />
          </FormField>
        </ThemeProvider>
      </>
    );
    const admin = document.querySelector('[data-theme="admin"]');
    const cms = document.querySelector('[data-theme="cms"]');
    expect(admin).not.toBe(cms);
    expect(admin?.textContent).toContain("Admin name");
    expect(cms?.textContent).toContain("CMS name");
    expect(admin?.querySelector("label")?.className).toContain("text-inherit");
    expect(admin?.querySelector("input")?.className).toContain("border-solid");
    expect(cms?.querySelector("input")?.className).toContain("focus-visible:border-[var(--color-focus");
    expect(cms?.querySelector("input")?.className).not.toContain("focus-visible:ring-2");
  });

  it("leaves a standalone input free of field presentation", () => {
    render(<Input aria-label="Alone" value="kept" onValueChange={() => undefined} />);
    const alone = screen.getByRole("textbox", { name: "Alone" }) as HTMLInputElement;
    expect(alone.value).toBe("kept");
    expect(alone.getAttribute("aria-describedby")).toBeNull();
    expect(alone.getAttribute("aria-invalid")).toBeNull();
  });
});
