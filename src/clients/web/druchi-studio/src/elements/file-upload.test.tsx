import { useState } from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ThemeProvider } from "@eaos/ui";
import type { TokenInputValue } from "@eaos/design-tokens";
import {
  FileUpload,
  Form,
  FormField,
  useFormState,
  type FileUploadMultipleProps,
  type FileUploadSingleProps,
  type FileUploadValue
} from "@eaos/ui";

type SingleValue = NonNullable<FileUploadSingleProps["value"]> extends File ? true : false;
type SingleEmpty = null extends FileUploadSingleProps["value"] ? true : false;
type SingleRejectsList = readonly File[] extends NonNullable<FileUploadSingleProps["value"]> ? false : true;
type MultipleValue = NonNullable<FileUploadMultipleProps["value"]> extends readonly File[] ? true : false;
type MultipleRejectsFile = File extends NonNullable<FileUploadMultipleProps["value"]> ? false : true;
type SingleCallback = Parameters<NonNullable<FileUploadSingleProps["onValueChange"]>>[0] extends File | null ? true : false;
type MultipleCallback = Parameters<NonNullable<FileUploadMultipleProps["onValueChange"]>>[0] extends readonly File[] ? true : false;
type ValueContract = FileUploadValue extends File | null | readonly File[] ? true : false;
const singleValue: SingleValue = true;
const singleEmpty: SingleEmpty = true;
const singleRejectsList: SingleRejectsList = true;
const multipleValue: MultipleValue = true;
const multipleRejectsFile: MultipleRejectsFile = true;
const singleCallback: SingleCallback = true;
const multipleCallback: MultipleCallback = true;
const valueContract: ValueContract = true;
void singleValue;
void singleEmpty;
void singleRejectsList;
void multipleValue;
void multipleRejectsFile;
void singleCallback;
void multipleCallback;
void valueContract;

const color = (value: string): TokenInputValue => ({ kind: "color", value });

function textFile(name: string, contents = "hello"): File {
  return new File([contents], name, { type: "text/plain", lastModified: 1_700_000_000_000 });
}

describe("FileUpload", () => {
  it("selects one controlled file and can select that file again after clearing", async () => {
    const user = userEvent.setup();
    const seen: Array<File | null> = [];
    const notes = textFile("notes.txt");
    function Document() {
      const [value, setValue] = useState<File | null>(null);
      return (
        <FileUpload
          aria-label="Document"
          className="caller-file"
          accept="text/plain,.txt"
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
        />
      );
    }
    render(<Document />);
    const input = screen.getByLabelText("Document") as HTMLInputElement;
    expect(input.type).toBe("file");
    expect(input.multiple).toBe(false);
    expect(input.getAttribute("accept")).toBe("text/plain,.txt");
    expect(input.value).toBe("");
    expect(screen.getByText("No file selected")).toBeTruthy();
    expect(input.className).toContain("border-solid");
    expect(input.className).toContain("focus-visible:border-[var(--color-focus");
    expect(input.className).not.toContain("focus-visible:ring-2");
    expect(input.parentElement?.className).toContain("caller-file");
    await user.upload(input, notes);
    expect(seen.at(-1)).toBe(notes);
    expect(screen.getByText("notes.txt")).toBeTruthy();
    expect(input.value).toBe("");
    await user.click(screen.getByRole("button", { name: "Clear selection" }));
    expect(seen.at(-1)).toBeNull();
    expect(screen.getByText("No file selected")).toBeTruthy();
    expect(input.value).toBe("");
    await user.upload(input, notes);
    expect(seen.filter((item) => item instanceof File)).toHaveLength(2);
    expect(screen.getByText("notes.txt")).toBeTruthy();
    expect(input.value).toBe("");
  });

  it("replaces a multiple selection and removes one file without reordering the rest", async () => {
    const user = userEvent.setup();
    const seen: Array<readonly File[]> = [];
    const alpha = textFile("alpha.txt");
    const beta = textFile("beta.txt");
    const gamma = textFile("gamma.txt");
    function Documents() {
      const [value, setValue] = useState<readonly File[]>([]);
      return (
        <FileUpload
          multiple
          aria-label="Documents"
          accept="text/plain"
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
        />
      );
    }
    render(<Documents />);
    const input = screen.getByLabelText("Documents") as HTMLInputElement;
    expect(input.multiple).toBe(true);
    expect(input.getAttribute("accept")).toBe("text/plain");
    expect(screen.getByText("No files selected")).toBeTruthy();
    await user.upload(input, [alpha, beta]);
    expect(seen.at(-1)?.map((file) => file.name)).toEqual(["alpha.txt", "beta.txt"]);
    expect(input.value).toBe("");
    await user.upload(input, [gamma]);
    expect(seen.at(-1)?.map((file) => file.name)).toEqual(["gamma.txt"]);
    expect(screen.queryByText("alpha.txt")).toBeNull();
    await user.upload(input, [alpha, beta, gamma]);
    await user.click(screen.getByRole("button", { name: "Remove beta.txt" }));
    expect(seen.at(-1)?.map((file) => file.name)).toEqual(["alpha.txt", "gamma.txt"]);
    expect(screen.queryByText("beta.txt")).toBeNull();
    expect(input.value).toBe("");
    await user.click(screen.getByRole("button", { name: "Clear selection" }));
    expect(seen.at(-1)).toEqual([]);
    expect(screen.getByText("No files selected")).toBeTruthy();
  });

  it("binds a file or a file list and leaves an incompatible value unchanged", async () => {
    const user = userEvent.setup();
    const notes = textFile("notes.txt");
    const alpha = textFile("alpha.txt");
    const beta = textFile("beta.txt");
    function Bound() {
      const form = useFormState({
        initialValues: { document: null as File | null, documents: [alpha, beta] as readonly File[], foreign: "notes.txt" }
      });
      const document = form.getField("document").value;
      const documents = form.getField("documents").value as readonly File[];
      return (
        <>
          <label htmlFor="document">Document</label>
          <FileUpload id="document" binding={form.register("document")} describedBy="document-error" />
          <p>Document {document instanceof File ? document.name : "empty"}</p>
          <p>Touched {String(form.getField("document").touched)}</p>
          <FileUpload multiple aria-label="Documents" binding={form.register("documents")} />
          <p>Count {documents.length}</p>
          <FileUpload aria-label="Foreign" binding={form.register("foreign")} />
          <p>Foreign {String(form.getField("foreign").value)}</p>
        </>
      );
    }
    render(<Bound />);
    expect(screen.getByText("Document empty")).toBeTruthy();
    expect(screen.getByText("alpha.txt")).toBeTruthy();
    expect(screen.getByText("beta.txt")).toBeTruthy();
    const foreign = screen.getByLabelText("Foreign");
    expect(foreign.parentElement?.textContent).toContain("No file selected");
    expect(screen.getByText("Foreign notes.txt")).toBeTruthy();
    await user.upload(screen.getByLabelText("Document"), notes);
    expect(screen.getByText("Document notes.txt")).toBeTruthy();
    fireEvent.blur(screen.getByLabelText("Document"));
    expect(screen.getByText("Touched true")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Remove alpha.txt" }));
    expect(screen.getByText("Count 1")).toBeTruthy();
    expect(screen.getByText("Foreign notes.txt")).toBeTruthy();
  });

  it("does not treat one file as a multiple selection", () => {
    const notes = textFile("notes.txt");
    function Bound() {
      const form = useFormState({ initialValues: { documents: notes } });
      return <FileUpload multiple aria-label="Documents" binding={form.register("documents")} />;
    }
    render(<Bound />);
    expect(screen.getByText("No files selected")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Remove notes.txt" })).toBeNull();
  });

  it("exposes required, disabled, invalid, described, and pending state", () => {
    const notes = textFile("notes.txt");
    render(
      <FileUpload
        aria-label="Document"
        required
        disabled
        invalid
        pending
        describedBy="document-error"
        aria-describedby="extra"
        value={notes}
        onValueChange={() => undefined}
      />
    );
    const input = screen.getByLabelText("Document") as HTMLInputElement;
    expect(input.required).toBe(false);
    expect(input.getAttribute("aria-required")).toBe("true");
    expect(input.disabled).toBe(true);
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toContain("document-error");
    expect(input.getAttribute("aria-describedby")).toContain("extra");
    expect(input.getAttribute("aria-describedby")).toContain("-selection");
    expect(input.getAttribute("data-pending")).toBe("true");
    expect(input.getAttribute("aria-busy")).toBe("true");
    expect(input.getAttribute("data-invalid")).toBe("true");
    expect(input.className).toContain("aria-invalid:border");
    expect((screen.getByRole("button", { name: "Clear selection" }) as HTMLButtonElement).disabled).toBe(true);
  });

  it("lets the form validator require a file after the native input is cleared", async () => {
    const user = userEvent.setup();
    const notes = textFile("notes.txt");
    const submitted: Array<File | null> = [];
    function UploadForm() {
      const form = useFormState({
        initialValues: { document: null as File | null },
        fields: {
          document: {
            validate: (value) =>
              value instanceof File ? [] : [{ path: "document", code: "required", message: "Choose a file." }]
          }
        },
        onSubmit: (values) => {
          submitted.push(values.document);
        }
      });
      const message = form.getField("document").issues[0]?.message;
      return (
        <Form form={form} aria-label="Upload">
          <FileUpload aria-label="Document" required binding={form.register("document")} />
          <button type="submit">Save</button>
          <p>{message ?? "No error"}</p>
        </Form>
      );
    }
    render(<UploadForm />);
    const input = screen.getByLabelText("Document") as HTMLInputElement;
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(submitted).toEqual([]);
    expect(screen.getByText("Choose a file.")).toBeTruthy();
    expect(input.required).toBe(false);
    expect(input.validity.valueMissing).toBe(false);
    await user.upload(input, notes);
    expect(input.value).toBe("");
    await user.click(screen.getByRole("button", { name: "Clear selection" }));
    expect(document.activeElement).toBe(input);
    await user.upload(input, notes);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(submitted).toEqual([notes]);
    expect(screen.getByText("No error")).toBeTruthy();
  });

  it("associates its label and reaches removal from the keyboard", async () => {
    const user = userEvent.setup();
    const notes = textFile("notes.txt");
    function Document() {
      const [value, setValue] = useState<readonly File[]>([notes, textFile("other.txt")]);
      return (
        <>
          <label htmlFor="packet">Packet</label>
          <FileUpload id="packet" multiple value={value} onValueChange={setValue} />
        </>
      );
    }
    render(<Document />);
    const input = screen.getByLabelText("Packet");
    await user.click(screen.getByText("Packet"));
    expect(document.activeElement).toBe(input);
    await user.tab();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Remove notes.txt" }));
    await user.keyboard("{Enter}");
    expect(screen.queryByText("notes.txt")).toBeNull();
    expect(screen.getByText("other.txt")).toBeTruthy();
  });

  it("connects a form field description and error to the file input", () => {
    render(
      <FormField id="attachment" label="Attachment" description="One document" error="Choose a file.">
        <FileUpload describedBy="caller-note" aria-describedby="extra" />
      </FormField>
    );
    const input = screen.getByLabelText("Attachment");
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toBe(
      "caller-note attachment-description attachment-error extra attachment-selection"
    );
    expect(document.getElementById("attachment-error")?.textContent).toContain("Choose a file.");
    expect(screen.getByText("No file selected")).toBeTruthy();
  });
});

describe("file upload themes", () => {
  it("renders the native file input in separate admin and cms themes", () => {
    const overrides = {
      admin: {
        "color.primary": color("#2563eb"),
        "color.accent": color("#14b8a6"),
        "color.background": color("#f5f7fb"),
        "color.surface": color("#ffffff"),
        "color.focus": color("#2563eb")
      },
      cms: {
        "color.primary": color("#7c3aed"),
        "color.accent": color("#c2410c"),
        "color.background": color("#fdf4ff"),
        "color.surface": color("#fff7ed"),
        "color.focus": color("#7c3aed")
      }
    };
    render(
      <>
        <ThemeProvider context="admin" contextOverrides={overrides.admin}>
          <FileUpload aria-label="Admin file" onValueChange={() => undefined} />
        </ThemeProvider>
        <ThemeProvider context="cms" contextOverrides={overrides.cms}>
          <FileUpload aria-label="CMS file" onValueChange={() => undefined} />
        </ThemeProvider>
      </>
    );
    const admin = document.querySelector('[data-theme="admin"]');
    const cms = document.querySelector('[data-theme="cms"]');
    expect(admin).not.toBe(cms);
    const adminInput = admin?.querySelector("input");
    const cmsInput = cms?.querySelector("input");
    expect(adminInput?.getAttribute("type")).toBe("file");
    expect(adminInput?.className).toContain("border-solid");
    expect(cmsInput?.className).toContain("focus-visible:border-[var(--color-focus");
    expect(cmsInput?.className).not.toContain("focus-visible:ring-2");
    expect((adminInput as HTMLInputElement | null)?.value).toBe("");
  });
});
