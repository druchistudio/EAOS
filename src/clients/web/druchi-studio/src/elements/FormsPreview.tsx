import { useState } from "react";
import type { ThemeContextName, TokenInputValue } from "@eaos/design-tokens";
import {
  Checkbox,
  DatePicker,
  DateRangePicker,
  Description,
  ErrorMessage,
  FieldArray,
  FieldGroup,
  FileUpload,
  Form,
  FormField,
  FormSection,
  FormWizard,
  Input,
  Label,
  RadioGroup,
  RequiredIndicator,
  Select,
  Switch,
  Textarea,
  ThemeProvider,
  TimePicker,
  useFormState,
  useTheme,
  type FieldIssue
} from "@eaos/ui";

const color = (value: string): TokenInputValue => ({ kind: "color", value });

const themes: Record<ThemeContextName, { title: string; primary: string; overrides: Record<string, TokenInputValue> }> = {
  admin: {
    title: "Admin theme",
    primary: "#2563eb",
    overrides: {
      "color.primary": color("#2563eb"),
      "color.accent": color("#14b8a6"),
      "color.background": color("#f5f7fb"),
      "color.surface": color("#ffffff"),
      "color.focus": color("#2563eb")
    }
  },
  cms: {
    title: "CMS theme",
    primary: "#7c3aed",
    overrides: {
      "color.primary": color("#7c3aed"),
      "color.accent": color("#c2410c"),
      "color.background": color("#fdf4ff"),
      "color.surface": color("#fff7ed"),
      "color.focus": color("#7c3aed")
    }
  }
};

function issue(path: string, code: string, message: string): FieldIssue {
  return { path, code, message };
}

export default function FormsPreview({ appearance = "light", focus }: { appearance?: "light" | "dark"; focus?: string }) {
  return (
    <section className="panel" style={{ marginTop: 16 }}>
      <div className="page-heading">
        <div>
          <div className="eyebrow">DRUCHI ELEMENTS</div>
          <h1>Forms Preview</h1>
          <p>Public form components from @eaos/ui. The same demo runs in separate Admin and CMS theme roots.</p>
        </div>
      </div>
      <nav aria-label="Forms preview sections" className="preview-row">
        <a href="#admin-forms">Admin forms</a>
        <a href="#cms-forms">CMS forms</a>
      </nav>
      <div className="two-col" style={{ marginTop: 16 }}>
        <ThemeColumn context="admin" appearance={appearance} focus={focus} />
        <ThemeColumn context="cms" appearance={appearance} focus={focus} />
      </div>
    </section>
  );
}

function ThemeColumn({ context, appearance, focus }: { context: ThemeContextName; appearance: "light" | "dark"; focus?: string }) {
  const theme = themes[context];
  const overrides = appearance === "dark" ? {
    ...theme.overrides,
    "color.primary": color("#78a7df"),
    "color.accent": color("#344b69"),
    "color.background": color("#111d2e"),
    "color.surface": color("#1b2738"),
    "color.foreground": color("#e7edf5"),
    "color.input": color("#52647b"),
    "color.focus": color("#93c5fd")
  } : theme.overrides;
  return (
    <ThemeProvider context={context} mode="applied" contextOverrides={overrides}>
      <ThemeFrame context={context} focus={focus} />
    </ThemeProvider>
  );
}

function ThemeFrame({ context, focus }: { context: ThemeContextName; focus?: string }) {
  const theme = useTheme();
  const copy = themes[context];
  return (
    <div id={`${context}-forms`} style={{ background: theme.values["color.background"], padding: 12 }}>
      <h2>{copy.title}</h2>
      <p>Primary {theme.values["color.primary"]}</p>
      <nav aria-label={`${copy.title} sections`} className="preview-row">
        <a href={`#${context}-controls`}>Controls</a>
        <a href={`#${context}-validation`}>Validation</a>
        <a href={`#${context}-array`}>Field array</a>
        <a href={`#${context}-wizard`}>Wizard</a>
        <a href={`#${context}-dates`}>Dates</a>
        <a href={`#${context}-files`}>Files</a>
      </nav>
      <FormsDemo prefix={context} focus={focus} />
    </div>
  );
}

function FormsDemo({ prefix, focus }: { prefix: string; focus?: string }) {
  if (focus === "field-array") return <ArrayDemo prefix={prefix} />;
  if (focus === "form-wizard") return <WizardDemo prefix={prefix} />;
  if (focus === "date-range-picker" || focus === "time-picker") return <DateDemo prefix={prefix} />;
  if (focus === "file-upload") return <FileDemo prefix={prefix} />;
  if (focus === "form" || focus === "form-field" || focus === "field-group" || focus === "form-section") {
    return <ControlsDemo prefix={prefix} />;
  }
  return (
    <>
      <ControlsDemo prefix={prefix} />
      <ValidationDemo prefix={prefix} />
      <ArrayDemo prefix={prefix} />
      <WizardDemo prefix={prefix} />
      <DateDemo prefix={prefix} />
      <FileDemo prefix={prefix} />
    </>
  );
}

function ControlsDemo({ prefix }: { prefix: string }) {
  const form = useFormState({
    initialValues: { name: "", notes: "", role: "member", agree: false, plan: "basic", alerts: false },
    mode: "change",
    fields: {
      name: {
        validate: (value) =>
          typeof value === "string" && (value.length === 0 || value.length >= 2)
            ? []
            : [issue("name", "length", "Use at least 2 characters.")]
      }
    }
  });
  const name = form.getField("name");
  return (
    <FormSection id={`${prefix}-controls`} title="Controls" headingLevel={3} className="panel">
      <Form form={form} aria-label={`${prefix} controls`}>
        <FieldGroup legend="Profile" description="Names, choices, and switches.">
          <FormField id={`${prefix}-name`} label="Given name" description="At least two characters." required error={name.issues}>
            <Input binding={form.register("name")} />
          </FormField>
          <FormField id={`${prefix}-notes`} label="Notes" description="Optional details.">
            <Textarea binding={form.register("notes")} rows={3} />
          </FormField>
          <FormField id={`${prefix}-role`} label="Role">
            <Select binding={form.register("role")}>
              <option value="member">Member</option>
              <option value="editor">Editor</option>
            </Select>
          </FormField>
          <FormField id={`${prefix}-agree`} label="Agree">
            <Checkbox binding={form.register("agree")} />
          </FormField>
          <FormField id={`${prefix}-plan`} description="One plan for this preview.">
            <RadioGroup
              label="Plan"
              name={`${prefix}-plan`}
              binding={form.register("plan")}
              options={[
                { value: "basic", label: "Basic" },
                { value: "team", label: "Team" }
              ]}
            />
          </FormField>
          <FormField id={`${prefix}-alerts`} label="Alerts">
            <Switch binding={form.register("alerts")} />
          </FormField>
        </FieldGroup>
      </Form>
      <p>
        Given name is {name.dirty ? "dirty" : "clean"} and {name.touched ? "touched" : "untouched"}.
      </p>
      <Label htmlFor={`${prefix}-locked`} disabled>
        Locked reference
      </Label>
      <Description id={`${prefix}-locked-description`}>Disabled values stay visible.</Description>
      <Input
        id={`${prefix}-locked`}
        disabled
        describedBy={`${prefix}-locked-description`}
        value="Studio preview"
        onValueChange={() => undefined}
      />
      <p>
        Required fields include a text alternative. <RequiredIndicator />
      </p>
    </FormSection>
  );
}

function ValidationDemo({ prefix }: { prefix: string }) {
  const [outcome, setOutcome] = useState("Not submitted");
  const form = useFormState({
    initialValues: { email: "", code: "" },
    mode: "change",
    fields: {
      email: {
        validate: (value) => {
          if (typeof value !== "string" || value.length === 0) return [issue("email", "required", "Email is required.")];
          if (!value.includes("@")) return [issue("email", "format", "Enter an email address.")];
          return [];
        }
      },
      code: {
        validate: (value, context) =>
          new Promise<readonly FieldIssue[]>((resolve) => {
            const timer = window.setTimeout(() => {
              resolve(value === "ready" ? [] : [issue("code", "code", "Enter ready.")]);
            }, 250);
            context.signal?.addEventListener("abort", () => window.clearTimeout(timer), { once: true });
          })
      }
    },
    validate: (values) =>
      typeof values.email === "string" && values.email.endsWith("@eaos.test")
        ? []
        : [issue("form", "domain", "Use an eaos.test address.")],
    onSubmit: async (values) => {
      if (values.email === "fail@eaos.test") throw new Error("Demo submit rejected");
      setOutcome(`Submitted ${values.email}`);
    }
  });
  const email = form.getField("email");
  const code = form.getField("code");
  return (
    <FormSection id={`${prefix}-validation`} title="Validation" headingLevel={3} className="panel">
      <Form form={form} aria-label={`${prefix} validation`}>
        <FormField id={`${prefix}-email`} label="Email address" description="Work address for this preview." required error={email.issues}>
          <Input binding={form.register("email")} />
        </FormField>
        <FormField id={`${prefix}-code`} label="Access code" description="The demo code is ready." error={code.issues}>
          <Input binding={form.register("code")} pending={code.pending} />
        </FormField>
        <ErrorMessage errors={form.issues.form} />
        <p>{code.pending ? "Checking code" : "Code idle"}</p>
        <div className="preview-row">
          <button
            type="button"
            onClick={() => {
              void form.submit().then(
                (accepted) => {
                  if (!accepted) setOutcome("Submission blocked");
                },
                (error: unknown) => {
                  setOutcome(`Submission failed: ${error instanceof Error ? error.message : "Demo submit rejected"}`);
                }
              );
            }}
          >
            Submit validation
          </button>
          <button
            type="button"
            onClick={() => {
              form.reset();
              setOutcome("Not submitted");
            }}
          >
            Reset validation
          </button>
        </div>
      </Form>
      <p>Validation result: {outcome}</p>
    </FormSection>
  );
}

function ArrayDemo({ prefix }: { prefix: string }) {
  const form = useFormState({
    initialValues: { people: [{ name: "Ada" }, { name: "Grace" }] }
  });
  return (
    <FormSection id={`${prefix}-array`} title="Field array" headingLevel={3} className="panel">
      <FieldArray form={form} name="people">
        {(array) => (
          <>
            {array.items.map((item, index) => (
              <div key={array.keys[index]}>
                <FormField id={`${prefix}-person-${array.keys[index]}`} label={`Person ${index + 1}`}>
                  <Input binding={form.register(`people.${index}.name`)} />
                </FormField>
                <div className="preview-row">
                  <button type="button" onClick={() => array.remove(index)}>
                    Remove person {index + 1}
                  </button>
                  <button type="button" disabled={index === 0} onClick={() => array.move(index, index - 1)}>
                    Move person {index + 1} up
                  </button>
                  <button type="button" disabled={index === array.items.length - 1} onClick={() => array.move(index, index + 1)}>
                    Move person {index + 1} down
                  </button>
                </div>
              </div>
            ))}
            <button type="button" onClick={() => array.append({ name: "" })}>
              Add person
            </button>
          </>
        )}
      </FieldArray>
    </FormSection>
  );
}

function WizardDemo({ prefix }: { prefix: string }) {
  const form = useFormState({
    initialValues: { accountEmail: "" },
    fields: {
      accountEmail: {
        validate: (value) =>
          typeof value === "string" && value.includes("@") ? [] : [issue("accountEmail", "required", "Account email is required.")]
      }
    }
  });
  const email = form.getField("accountEmail");
  return (
    <FormSection id={`${prefix}-wizard`} title="Wizard" headingLevel={3} className="panel">
      <FormWizard
        form={form}
        steps={[
          { id: "account", label: "Account", fields: ["accountEmail"] },
          { id: "review", label: "Review" }
        ]}
      >
        {(wizard) =>
          wizard.index === 0 ? (
            <FormField id={`${prefix}-account-email`} label="Account email" required error={email.issues}>
              <Input binding={form.register("accountEmail")} />
            </FormField>
          ) : (
            <p>Review {String(form.values.accountEmail)}</p>
          )
        }
      </FormWizard>
    </FormSection>
  );
}

function DateDemo({ prefix }: { prefix: string }) {
  const form = useFormState({
    initialValues: { day: "2026-12-01", opens: "09:30", stay: { start: "", end: "" } }
  });
  const stay = form.values.stay;
  const reversed = stay.start.length > 0 && stay.end.length > 0 && stay.start > stay.end;
  const partial = (stay.start.length > 0) !== (stay.end.length > 0);
  const rangeMessage = reversed ? "Start is after the end." : undefined;
  return (
    <FormSection id={`${prefix}-dates`} title="Dates" headingLevel={3} className="panel">
      <FormField id={`${prefix}-day`} label="Start date">
        <DatePicker binding={form.register("day")} />
      </FormField>
      <FormField id={`${prefix}-opens`} label="Opens at">
        <TimePicker binding={form.register("opens")} />
      </FormField>
      <FormField id={`${prefix}-stay`} label="Stay" error={rangeMessage}>
        <DateRangePicker startLabel="Arrival" endLabel="Departure" binding={form.register("stay")} />
      </FormField>
      <p>
        {reversed ? "Range order reversed" : partial ? "Range incomplete" : stay.start.length > 0 ? "Range in order" : "Range empty"}
      </p>
    </FormSection>
  );
}

function FileDemo({ prefix }: { prefix: string }) {
  const [outcome, setOutcome] = useState("No file saved");
  const form = useFormState({
    initialValues: { attachment: null as File | null, documents: [] as File[] },
    fields: {
      attachment: {
        validate: (value) => (value instanceof File ? [] : [issue("attachment", "required", "Choose a file.")])
      }
    },
    onSubmit: (values) => {
      setOutcome(values.attachment instanceof File ? `Saved ${values.attachment.name}` : "No file saved");
    }
  });
  const attachment = form.getField("attachment");
  return (
    <FormSection id={`${prefix}-files`} title="Files" headingLevel={3} className="panel">
      <Form form={form} aria-label={`${prefix} files`}>
        <FormField id={`${prefix}-attachment`} label="Attachment" required error={attachment.issues}>
          <FileUpload required binding={form.register("attachment")} />
        </FormField>
        <FormField id={`${prefix}-documents`} label="Documents">
          <FileUpload multiple binding={form.register("documents")} />
        </FormField>
        <button
          type="button"
          onClick={() => {
            void form.submit().then((accepted) => {
              if (!accepted) setOutcome("File save blocked");
            });
          }}
        >
          Save files
        </button>
      </Form>
      <p>File result: {outcome}</p>
    </FormSection>
  );
}
