import { useRef } from "react";
import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ThemeProvider } from "@eaos/ui";
import type { TokenInputValue } from "@eaos/design-tokens";
import {
  FieldArray,
  FieldGroup,
  Form,
  FormField,
  FormSection,
  FormWizard,
  Input,
  useFormState,
  type FieldIssue,
  type FormWizardApi
} from "@eaos/ui";

interface Deferred<T> {
  promise: Promise<T>;
  resolve: (value: T) => void;
}

function deferred<T>(): Deferred<T> {
  let resolve: (value: T) => void = () => undefined;
  const promise = new Promise<T>((next) => {
    resolve = next;
  });
  return { promise, resolve };
}

function issue(path: string, code: string, message: string): FieldIssue {
  return { path, code, message };
}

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

describe("Form", () => {
  it("submits through the form runtime and keeps native attributes", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    function EmailForm() {
      const form = useFormState({ initialValues: { email: "ada@example.com" }, onSubmit });
      return (
        <Form form={form} aria-label="Profile" name="profile" className="caller-form">
          <Input aria-label="Email" binding={form.register("email")} />
          <button type="submit">Save</button>
        </Form>
      );
    }
    render(<EmailForm />);
    const form = screen.getByRole("form", { name: "Profile" });
    expect(form.tagName).toBe("FORM");
    expect(form.getAttribute("name")).toBe("profile");
    expect(form.className).toContain("caller-form");
    expect(form.className).toContain("grid");
    await user.click(screen.getByRole("textbox", { name: "Email" }));
    await user.keyboard("{Enter}");
    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(onSubmit).toHaveBeenCalledWith({ email: "ada@example.com" });
    expect(screen.getByRole("form", { name: "Profile" })).toBe(form);
  });

  it("does not call the callback when validation fails", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    function EmailForm() {
      const form = useFormState({
        initialValues: { email: "" },
        onSubmit,
        fields: {
          email: {
            validate: (value) => (typeof value === "string" && value.length > 0 ? [] : [issue("email", "required", "Email is required.")])
          }
        }
      });
      const field = form.getField("email");
      return (
        <Form form={form}>
          <FormField id="email" label="Email" error={field.issues}>
            <Input binding={form.register("email")} />
          </FormField>
          <button type="submit">Save</button>
        </Form>
      );
    }
    render(<EmailForm />);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(onSubmit).not.toHaveBeenCalled();
    expect(document.getElementById("email-error")?.textContent).toContain("Email is required.");
  });

  it("waits for async validation and for the callback", async () => {
    const runs: Deferred<readonly FieldIssue[]>[] = [];
    const saved = deferred<void>();
    const onSubmit = vi.fn(() => saved.promise);
    function EmailForm() {
      const form = useFormState({
        initialValues: { email: "ada@example.com" },
        onSubmit,
        fields: {
          email: {
            validate: () => {
              const next = deferred<readonly FieldIssue[]>();
              runs.push(next);
              return next.promise;
            }
          }
        }
      });
      return (
        <Form form={form} aria-label="Profile">
          <Input aria-label="Email" binding={form.register("email")} />
          <button type="submit">Save</button>
        </Form>
      );
    }
    render(<EmailForm />);
    await userEvent.setup().click(screen.getByRole("button", { name: "Save" }));
    expect(onSubmit).not.toHaveBeenCalled();
    await act(async () => {
      runs[0]?.resolve([]);
      await runs[0]?.promise;
    });
    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("form", { name: "Profile" }).getAttribute("data-submitting")).toBe("true");
    await act(async () => {
      saved.resolve();
      await saved.promise;
    });
    expect(screen.getByRole("form", { name: "Profile" }).getAttribute("data-submitting")).toBeNull();
  });

  it("keeps a rejected callback on the submit promise and blocks a disabled form", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn(() => {
      throw new Error("nope");
    });
    let submit: (() => Promise<boolean>) | undefined;
    function EmailForm({ disabled }: { disabled: boolean }) {
      const form = useFormState({ initialValues: { email: "ada@example.com" }, onSubmit });
      submit = () => form.submit();
      return (
        <Form form={form} aria-label="Profile" disabled={disabled}>
          <button type="submit">Save</button>
        </Form>
      );
    }
    const view = render(<EmailForm disabled={false} />);
    await expect(submit?.()).rejects.toThrow("nope");
    view.rerender(<EmailForm disabled />);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("form", { name: "Profile" }).getAttribute("data-disabled")).toBe("true");
  });
});

describe("FieldGroup", () => {
  it("groups controls with a legend, description, and disabled state", async () => {
    const user = userEvent.setup();
    const { rerender } = render(
      <FieldGroup legend="Address" description="Where to send it" className="caller-group" aria-describedby="extra">
        <input id="city" aria-label="City" aria-describedby="keep" />
      </FieldGroup>
    );
    const group = screen.getByRole("group", { name: "Address" });
    expect(group.tagName).toBe("FIELDSET");
    expect(group.className).toContain("caller-group");
    expect(group.getAttribute("aria-describedby")).toContain("description");
    expect(group.getAttribute("aria-describedby")).toContain("extra");
    expect(group.textContent).toContain("Where to send it");
    expect(screen.getByRole("textbox", { name: "City" }).getAttribute("aria-describedby")).toBe("keep");
    await user.tab();
    expect(document.activeElement).toBe(screen.getByRole("textbox", { name: "City" }));
    rerender(
      <FieldGroup legend="Address" disabled>
        <input id="city" aria-label="City" />
      </FieldGroup>
    );
    const disabledGroup = screen.getByRole("group", { name: "Address" }) as HTMLFieldSetElement;
    const city = screen.getByRole("textbox", { name: "City" });
    expect(disabledGroup.disabled).toBe(true);
    expect(disabledGroup.contains(city)).toBe(true);
    expect(city.matches(":disabled")).toBe(true);
  });
});

describe("FieldArray", () => {
  it("appends, inserts, removes, moves, replaces, and clears without changing siblings", async () => {
    const user = userEvent.setup();
    const initial = { contacts: [{ id: "ada", name: "Ada" }], title: "Hello" };
    const added = { id: "grace", name: "Grace" };
    function Contacts() {
      const form = useFormState({ initialValues: initial });
      const first = useRef((form.values.contacts as { id: string; name: string }[])[0]);
      const items = form.values.contacts as { id: string; name: string }[];
      return (
        <FieldArray form={form} name="contacts" className="caller-array" itemKey={(item) => String((item as { id?: string }).id)}>
          {(array) => (
            <div>
              <p>Names {items.map((item) => item.name).join(",")}</p>
              <p>Title {String(form.values.title)}</p>
              <p>Same {String(items[0] === first.current)}</p>
              {array.items.map((item, index) => (
                <span key={array.keys[index]} data-key={array.keys[index]}>
                  {(item as { name: string }).name}
                </span>
              ))}
              <button type="button" onClick={() => array.append(added)}>Append</button>
              <button type="button" onClick={() => array.insert(0, { id: "cleo", name: "Cleo" })}>Insert</button>
              <button type="button" onClick={() => array.remove(0)}>Remove</button>
              <button type="button" onClick={() => array.move(0, 1)}>Move</button>
              <button type="button" onClick={() => array.replace(1, { id: "grace", name: "Grace Hopper" })}>Replace</button>
              <button type="button" onClick={() => array.remove(9)}>Remove missing</button>
              <button type="button" onClick={() => array.clear()}>Clear</button>
            </div>
          )}
        </FieldArray>
      );
    }
    render(<Contacts />);
    expect(document.querySelector(".caller-array")).toBeTruthy();
    expect(screen.getByText("Names Ada").parentElement?.querySelector("[data-key='ada']")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Append" }));
    added.name = "Changed";
    expect(screen.getByText("Names Ada,Grace")).toBeTruthy();
    expect(screen.getByText("Same true")).toBeTruthy();
    expect(screen.getByText("Title Hello")).toBeTruthy();
    expect(initial.contacts.map((item) => item.name)).toEqual(["Ada"]);
    await user.click(screen.getByRole("button", { name: "Insert" }));
    expect(screen.getByText("Names Cleo,Ada,Grace")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Remove" }));
    expect(screen.getByText("Names Ada,Grace")).toBeTruthy();
    expect(document.querySelector("[data-key='ada']")?.textContent).toBe("Ada");
    await user.click(screen.getByRole("button", { name: "Move" }));
    expect(screen.getByText("Names Grace,Ada")).toBeTruthy();
    expect(document.querySelector("[data-key='grace']")?.textContent).toBe("Grace");
    await user.click(screen.getByRole("button", { name: "Replace" }));
    expect(screen.getByText("Names Grace,Grace Hopper")).toBeTruthy();
    expect(screen.getByText("Title Hello")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Remove missing" }));
    expect(screen.getByText("Names Grace,Grace Hopper")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Clear" }));
    expect(screen.getByText("Names")).toBeTruthy();
  });

  it("rejects a non-array path and creates a missing array", async () => {
    const user = userEvent.setup();
    function Arrays() {
      const form = useFormState({ initialValues: { fixed: "nope", notes: undefined } });
      return (
        <>
          <FieldArray form={form} name="fixed">
            {(array) => <button type="button" onClick={() => array.append({ name: "Ada" })}>Append fixed</button>}
          </FieldArray>
          <FieldArray form={form} name="notes">
            {(array) => <button type="button" onClick={() => array.append("Ada")}>Append notes</button>}
          </FieldArray>
          <p>Fixed {String(form.values.fixed)}</p>
          <p>Notes {Array.isArray(form.values.notes) ? (form.values.notes as string[]).join(",") : "missing"}</p>
        </>
      );
    }
    render(<Arrays />);
    await user.click(screen.getByRole("button", { name: "Append fixed" }));
    expect(screen.getByText("Fixed nope")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Append notes" }));
    expect(screen.getByText("Notes Ada")).toBeTruthy();
  });

  it("moves issues and touched state with the item", async () => {
    function Items() {
      const form = useFormState({
        initialValues: { items: [{ name: "Ada" }, { name: "Grace" }], title: "Hello" },
        mode: "change",
        fields: {
          "items.1.name": {
            validate: (value, context) => (value === "bad" ? [issue(context.path, "format", "Bad name.")] : [])
          }
        }
      });
      const issueText = Object.entries(form.issues)
        .map(([path, list]) => `${path}:${list?.map((entry) => `${entry.path}:${entry.message}`).join("|") ?? ""}`)
        .join(" ");
      return (
        <FieldArray form={form} name="items">
          {(array) => (
            <div>
              <p>Issues {issueText}</p>
              <p>Touched {String(form.getField("items.0.name").touched)} {String(form.getField("items.1.name").touched)}</p>
              <p>Title {String(form.values.title)}</p>
              <button type="button" onClick={() => form.setValue("items.1.name", "bad")}>Mark</button>
              <button type="button" onClick={() => form.touch("items.1.name")}>Touch</button>
              <button type="button" onClick={() => form.setValue("items.0.name", "editing")}>Edit</button>
              <button type="button" onClick={() => array.remove(0)}>Remove</button>
            </div>
          )}
        </FieldArray>
      );
    }
    render(<Items />);
    const user = userEvent.setup();
    await user.click(screen.getByRole("button", { name: "Mark" }));
    await user.click(screen.getByRole("button", { name: "Touch" }));
    expect(screen.getByText("Issues items.1.name:items.1.name:Bad name.")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Remove" }));
    expect(screen.getByText("Issues items.0.name:items.0.name:Bad name.")).toBeTruthy();
    expect(screen.getByText("Touched true false")).toBeTruthy();
    expect(screen.getByText("Title Hello")).toBeTruthy();
  });

  it("does not apply an in-flight result for a removed item", async () => {
    const signals: AbortSignal[] = [];
    const runs: Deferred<readonly FieldIssue[]>[] = [];
    function Items() {
      const form = useFormState({
        initialValues: { items: [{ name: "Ada" }, { name: "Grace" }] },
        mode: "change",
        fields: {
          "items.0.name": {
            validate: (_value, context) => {
              if (context.signal) signals.push(context.signal);
              const next = deferred<readonly FieldIssue[]>();
              runs.push(next);
              return next.promise;
            }
          }
        }
      });
      const issueText = Object.entries(form.issues)
        .map(([path, list]) => `${path}:${list?.map((entry) => entry.message).join("|") ?? ""}`)
        .join(" ");
      return (
        <FieldArray form={form} name="items">
          {(array) => (
            <div>
              <p>Issues {issueText}</p>
              <button type="button" onClick={() => form.setValue("items.0.name", "editing")}>Edit</button>
              <button type="button" onClick={() => array.remove(0)}>Remove</button>
            </div>
          )}
        </FieldArray>
      );
    }
    render(<Items />);
    const user = userEvent.setup();
    await user.click(screen.getByRole("button", { name: "Edit" }));
    expect(runs).toHaveLength(1);
    await user.click(screen.getByRole("button", { name: "Remove" }));
    expect(signals[0]?.aborted).toBe(true);
    await act(async () => {
      runs[0]?.resolve([issue("items.0.name", "late", "Late error.")]);
      await runs[0]?.promise;
    });
    expect(screen.getByText("Issues", { exact: false }).textContent).toBe("Issues ");
  });

  it("keeps a nested array edit inside that array", async () => {
    const user = userEvent.setup();
    function Order() {
      const form = useFormState({ initialValues: { order: { id: "o1", lines: [{ name: "Ada" }] } } });
      const lines = (form.values.order as { lines: { name: string }[] }).lines;
      return (
        <FieldArray form={form} name="order.lines">
          {(array) => (
            <div>
              <p>Lines {lines.map((line) => line.name).join(",")}</p>
              <p>Order {String((form.values.order as { id: string }).id)}</p>
              <button type="button" onClick={() => array.append({ name: "Grace" })}>Append line</button>
            </div>
          )}
        </FieldArray>
      );
    }
    render(<Order />);
    await user.click(screen.getByRole("button", { name: "Append line" }));
    expect(screen.getByText("Lines Ada,Grace")).toBeTruthy();
    expect(screen.getByText("Order o1")).toBeTruthy();
  });
});

describe("FormSection", () => {
  it("uses a chosen heading level and can nest", () => {
    render(
      <FormSection id="profile" title="Profile" description="Public details" className="caller-section">
        <FormSection title="Address" headingLevel={3}>
          <p>Street</p>
        </FormSection>
      </FormSection>
    );
    const section = document.getElementById("profile");
    expect(section?.tagName).toBe("SECTION");
    expect(section?.className).toContain("caller-section");
    expect(section?.getAttribute("aria-labelledby")).toBe("profile-title");
    expect(screen.getByRole("heading", { level: 2, name: "Profile" }).id).toBe("profile-title");
    expect(screen.getByRole("heading", { level: 3, name: "Address" })).toBeTruthy();
    expect(document.getElementById("profile-description")?.textContent).toBe("Public details");
  });
});

describe("FormWizard", () => {
  it("moves between steps, keeps values, and does not submit while navigating", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    let wizard: FormWizardApi | undefined;
    function Steps() {
      const form = useFormState({ initialValues: { name: "" }, onSubmit });
      return (
        <Form form={form}>
          <FormWizard
            form={form}
            steps={[
              { id: "account", label: "Account", description: "Who you are" },
              { id: "review", label: "Review" },
              { id: "billing", label: "Billing", disabled: true }
            ]}
          >
            {(api) => {
              wizard = api;
              return api.index === 0 ? <Input aria-label="Name" binding={form.register("name")} /> : <p>Review body</p>;
            }}
          </FormWizard>
          <button type="submit">Save</button>
        </Form>
      );
    }
    render(<Steps />);
    expect(screen.getByRole("heading", { name: "Account" })).toBeTruthy();
    expect(screen.getByText("Current")).toBeTruthy();
    expect(screen.getByText("Not started")).toBeTruthy();
    expect(screen.getByText("Who you are")).toBeTruthy();
    expect((screen.getByRole("button", { name: "Previous" }) as HTMLButtonElement).disabled).toBe(true);
    expect((screen.getByRole("button", { name: "Billing" }) as HTMLButtonElement).disabled).toBe(true);
    await user.type(screen.getByRole("textbox", { name: "Name" }), "A");
    await user.click(screen.getByRole("button", { name: "Next" }));
    expect(document.activeElement).toBe(screen.getByRole("heading", { name: "Review" }));
    expect(screen.getByText("Completed")).toBeTruthy();
    expect(onSubmit).not.toHaveBeenCalled();
    let moved = true;
    await act(async () => {
      moved = (await wizard?.goTo(2)) ?? true;
    });
    expect(moved).toBe(false);
    expect(screen.getByRole("heading", { name: "Review" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Previous" }));
    expect((screen.getByRole("textbox", { name: "Name" }) as HTMLInputElement).value).toBe("A");
    await user.click(screen.getByRole("button", { name: "Next" }));
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(onSubmit).toHaveBeenCalledWith({ name: "A" });
  });

  it("blocks forward navigation until the current step is valid", async () => {
    const runs: Deferred<readonly FieldIssue[]>[] = [];
    let wizard: FormWizardApi | undefined;
    function Steps({ asyncCheck }: { asyncCheck: boolean }) {
      const form = useFormState({
        initialValues: { email: "" },
        fields: {
          email: {
            validate: (value) => {
              if (asyncCheck) {
                const next = deferred<readonly FieldIssue[]>();
                runs.push(next);
                return next.promise;
              }
              return typeof value === "string" && value.length > 0 ? [] : [issue("email", "required", "Email is required.")];
            }
          }
        }
      });
      const field = form.getField("email");
      return (
        <FormWizard
          form={form}
          className="caller-wizard"
          steps={[
            { id: "account", label: "Account", fields: ["email"] },
            { id: "review", label: "Review" }
          ]}
        >
          {(api) => {
            wizard = api;
            return (
              <div>
                <Input aria-label="Email" binding={form.register("email")} />
                <p>{field.issues[0]?.message}</p>
              </div>
            );
          }}
        </FormWizard>
      );
    }
    const view = render(<Steps asyncCheck={false} />);
    expect(document.querySelector(".caller-wizard")).toBeTruthy();
    let accepted = true;
    await act(async () => {
      accepted = (await wizard?.next()) ?? true;
    });
    expect(accepted).toBe(false);
    expect(screen.getByRole("heading", { name: "Account" })).toBeTruthy();
    expect(screen.getByText("Invalid")).toBeTruthy();
    expect(screen.getByText("Email is required.")).toBeTruthy();
    let atReview = false;
    await act(async () => {
      atReview = (await wizard?.goTo(1)) ?? true;
    });
    expect(atReview).toBe(false);

    view.rerender(<Steps asyncCheck />);
    const pending = wizard?.next();
    expect(screen.getByRole("heading", { name: "Account" })).toBeTruthy();
    await act(async () => {
      runs[0]?.resolve([]);
      await runs[0]?.promise;
      await pending;
    });
    expect(screen.getByRole("heading", { name: "Review" })).toBeTruthy();
  });
});

describe("Form composition", () => {
  it("submits one form made from a section, group, field, and input", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    function Profile() {
      const form = useFormState({ initialValues: { city: "Paris" }, onSubmit });
      return (
        <Form form={form}>
          <FormSection id="place" title="Place">
            <FieldGroup legend="Location">
              <FormField id="city" label="City">
                <Input binding={form.register("city")} />
              </FormField>
            </FieldGroup>
          </FormSection>
          <button type="submit">Save</button>
        </Form>
      );
    }
    render(<Profile />);
    expect(screen.getByRole("heading", { name: "Place" })).toBeTruthy();
    expect(screen.getByRole("group", { name: "Location" })).toBeTruthy();
    expect((screen.getByRole("textbox", { name: "City" }) as HTMLInputElement).value).toBe("Paris");
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(onSubmit).toHaveBeenCalledWith({ city: "Paris" });
  });

  it("renders in separate admin and cms themes", () => {
    function Themed({ context, label }: { context: "admin" | "cms"; label: string }) {
      const form = useFormState({ initialValues: { name: label } });
      const overrides = context === "admin" ? adminOverrides : cmsOverrides;
      return (
        <ThemeProvider context={context} contextOverrides={overrides}>
          <Form form={form}>
            <Input aria-label={label} binding={form.register("name")} />
          </Form>
        </ThemeProvider>
      );
    }
    render(
      <>
        <Themed context="admin" label="Admin name" />
        <Themed context="cms" label="CMS name" />
      </>
    );
    const admin = document.querySelector('[data-theme="admin"]');
    const cms = document.querySelector('[data-theme="cms"]');
    expect(admin).not.toBe(cms);
    expect(admin?.querySelector("form")?.className).toContain("grid");
    expect(admin?.querySelector("input")?.className).toContain("border-solid");
    expect(cms?.querySelector("input")?.className).toContain("focus-visible:border-[var(--color-focus");
    expect(cms?.querySelector("input")?.className).not.toContain("focus-visible:ring-2");
  });
});
