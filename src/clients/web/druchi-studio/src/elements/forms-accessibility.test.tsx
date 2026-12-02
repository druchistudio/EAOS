import { useState } from "react";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import {
  Checkbox,
  DatePicker,
  ErrorMessage,
  FieldArray,
  Form,
  FormWizard,
  Input,
  Select,
  TimePicker,
  useFormState
} from "@eaos/ui";

describe("forms accessibility verification", () => {
  it("tabs forward and backward through named native controls", async () => {
    const user = userEvent.setup();
    render(
      <form aria-label="Profile">
        <label htmlFor="given-name">Given name</label>
        <Input id="given-name" value="" onValueChange={() => undefined} />
        <label htmlFor="role">Role</label>
        <Select id="role" value="member" onValueChange={() => undefined}>
          <option value="member">Member</option>
          <option value="admin">Admin</option>
        </Select>
        <label htmlFor="agree">Agree</label>
        <Checkbox id="agree" value={false} onValueChange={() => undefined} />
      </form>
    );
    const name = screen.getByRole("textbox", { name: "Given name" });
    const role = screen.getByRole("combobox", { name: "Role" });
    const agree = screen.getByRole("checkbox", { name: "Agree" });
    await user.tab();
    expect(document.activeElement).toBe(name);
    await user.tab();
    expect(document.activeElement).toBe(role);
    await user.tab();
    expect(document.activeElement).toBe(agree);
    await user.tab({ shift: true });
    expect(document.activeElement).toBe(role);
    await user.tab({ shift: true });
    expect(document.activeElement).toBe(name);
  });

  it("activates a checkbox with Space and leaves select and date values to the native control", async () => {
    const user = userEvent.setup();
    function Controls() {
      const [agreed, setAgreed] = useState(false);
      return (
        <>
          <label htmlFor="agree">Agree</label>
          <Checkbox id="agree" value={agreed} onValueChange={setAgreed} />
          <label htmlFor="role">Role</label>
          <Select id="role" value="member" onValueChange={() => undefined}>
            <option value="member">Member</option>
            <option value="admin">Admin</option>
          </Select>
          <DatePicker aria-label="Start" value="2026-12-01" onValueChange={() => undefined} />
          <TimePicker aria-label="Opens" value="09:30" onValueChange={() => undefined} />
        </>
      );
    }
    render(<Controls />);
    const agree = screen.getByRole("checkbox", { name: "Agree" });
    agree.focus();
    await user.keyboard("[Space]");
    expect((agree as HTMLInputElement).checked).toBe(true);
    const role = screen.getByRole("combobox", { name: "Role" }) as HTMLSelectElement;
    const start = screen.getByLabelText("Start") as HTMLInputElement;
    const opens = screen.getByLabelText("Opens") as HTMLInputElement;
    expect(role.tagName).toBe("SELECT");
    expect(start.type).toBe("date");
    expect(opens.type).toBe("time");
    role.focus();
    await user.keyboard("{ArrowDown}");
    start.focus();
    await user.keyboard("{ArrowUp}");
    opens.focus();
    await user.keyboard("{ArrowUp}");
    expect(role.value).toBe("member");
    expect(start.value).toBe("2026-12-01");
    expect(opens.value).toBe("09:30");
  });

  it("moves wizard focus with Enter and keeps it when validation blocks the step", async () => {
    const user = userEvent.setup();
    function Steps({ block }: { block: boolean }) {
      const form = useFormState({
        initialValues: { email: "" },
        fields: {
          email: {
            validate: (value) =>
              block || (typeof value === "string" && value.length > 0)
                ? []
                : [{ path: "email", code: "required", message: "Email is required." }]
          }
        }
      });
      return (
        <Form form={form} aria-label="Wizard">
          <FormWizard
            form={form}
            steps={[
              { id: "account", label: "Account", fields: ["email"] },
              { id: "review", label: "Review" }
            ]}
          >
            {(wizard) =>
              wizard.index === 0 ? <Input aria-label="Email" binding={form.register("email")} /> : <p>Review body</p>
            }
          </FormWizard>
        </Form>
      );
    }
    const view = render(<Steps block={false} />);
    const next = screen.getByRole("button", { name: "Next" });
    await user.click(next);
    expect(await screen.findByText("Invalid")).toBeTruthy();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Next" }));
    expect(screen.getByRole("heading", { name: "Account" })).toBeTruthy();
    view.rerender(<Steps block />);
    screen.getByRole("button", { name: "Next" }).focus();
    await user.keyboard("{Enter}");
    expect(await screen.findByRole("heading", { name: "Review" })).toBe(document.activeElement);
  });

  it("keeps one error region mounted while its message stays or changes", () => {
    const view = render(<ErrorMessage id="email-error" errors="Email is required." />);
    const region = document.getElementById("email-error");
    expect(region?.getAttribute("aria-live")).toBe("polite");
    expect(region?.getAttribute("role")).toBeNull();
    view.rerender(<ErrorMessage id="email-error" errors="Email is required." />);
    expect(document.getElementById("email-error")).toBe(region);
    view.rerender(<ErrorMessage id="email-error" errors="Use a work address." />);
    expect(document.getElementById("email-error")).toBe(region);
    expect(region?.textContent).toContain("Use a work address.");
    view.rerender(<ErrorMessage id="email-error" errors={[]} />);
    expect(document.getElementById("email-error")).toBeNull();
  });

  it("drops focus to the document when a caller removes the focused array item", async () => {
    const user = userEvent.setup();
    function People() {
      const form = useFormState({ initialValues: { people: [{ name: "Ada" }, { name: "Grace" }] } });
      return (
        <FieldArray form={form} name="people">
          {(array) =>
            array.items.map((item, index) => {
              const label = typeof item === "object" && item !== null && "name" in item ? String(item.name) : String(index);
              return (
                <div key={array.keys[index]}>
                  <Input aria-label={`Name ${label}`} value={label} onValueChange={() => undefined} />
                  <button type="button" onClick={() => array.remove(index)}>
                    Remove {label}
                  </button>
                </div>
              );
            })
          }
        </FieldArray>
      );
    }
    render(<People />);
    const remove = screen.getByRole("button", { name: "Remove Ada" });
    remove.focus();
    await user.keyboard("{Enter}");
    expect(screen.queryByRole("button", { name: "Remove Ada" })).toBeNull();
    expect(screen.getByRole("button", { name: "Remove Grace" })).toBeTruthy();
    expect(document.activeElement).toBe(document.body);
  });
});
