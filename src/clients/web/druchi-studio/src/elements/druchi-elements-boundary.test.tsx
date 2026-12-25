import type { ButtonHTMLAttributes } from "react";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import * as elements from "@eaos/ui";
import {
  Button,
  DATA_TABLE_COMPATIBILITY,
  FORMS_COMPATIBILITY,
  Checkbox,
  DataTable,
  DatePicker,
  DateRangePicker,
  DRUCHI_ELEMENTS_PACKAGE,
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
  Lookup,
  RadioGroup,
  RequiredIndicator,
  Select,
  Slider,
  Switch,
  Textarea,
  TimePicker,
  useFormState,
  type ButtonProps,
  type DruChiElementProps,
  type DruChiElementVariant
} from "@eaos/ui";

type ValueExport = keyof typeof import("@eaos/ui");
type ExpectedValueExport = "BUTTON_COMPATIBILITY" | "BUTTON_TOKEN_REQUIREMENTS" | "Button" | "Checkbox" | "DATA_TABLE_COMPATIBILITY" | "DRUCHI_ELEMENTS_PACKAGE" | "DataTable" | "DatePicker" | "DateRangePicker" | "Description" | "ErrorMessage" | "FORMS_COMPATIBILITY" | "FieldArray" | "FieldGroup" | "FileUpload" | "Form" | "FormField" | "FormSection" | "FormWizard" | "Input" | "Label" | "Lookup" | "RadioGroup" | "RequiredIndicator" | "Select" | "Slider" | "Switch" | "Textarea" | "ThemeProvider" | "TimePicker" | "useFormState" | "useTheme";
type ExpectedValueExportsAreAvailable = Exclude<ExpectedValueExport, ValueExport> extends never ? true : false;
type ExistingPropsAccepted = DruChiElementProps extends { id?: string; className?: string; disabled?: boolean } ? true : false;
type VariantMatches =
  NonNullable<ButtonProps["variant"]> extends DruChiElementVariant
    ? DruChiElementVariant extends NonNullable<ButtonProps["variant"]>
      ? true
      : false
    : false;
type SizeMatches = NonNullable<ButtonProps["size"]> extends "sm" | "md" | "lg"
  ? "sm" | "md" | "lg" extends NonNullable<ButtonProps["size"]>
    ? true
    : false
  : false;
type PropsUseNativeButton = ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, "size"> ? true : false;
type UnknownVariantRejected = "primary" extends NonNullable<ButtonProps["variant"]> ? false : true;

const expectedValueExportsAreAvailable: ExpectedValueExportsAreAvailable = true;
const existingPropsAccepted: ExistingPropsAccepted = true;
const variantMatches: VariantMatches = true;
const sizeMatches: SizeMatches = true;
const propsUseNativeButton: PropsUseNativeButton = true;
const unknownVariantRejected: UnknownVariantRejected = true;
void expectedValueExportsAreAvailable;
void existingPropsAccepted;
void variantMatches;
void sizeMatches;
void propsUseNativeButton;
void unknownVariantRejected;

const variants = ["default", "secondary", "outline", "ghost", "success", "danger", "info"] as const satisfies readonly DruChiElementVariant[];
const sizes = ["sm", "md", "lg"] as const satisfies readonly NonNullable<ButtonProps["size"]>[];

describe("DruChi Elements Button boundary", () => {
  it("exposes only the approved public runtime exports", () => {
    expect(DRUCHI_ELEMENTS_PACKAGE).toBe("@eaos/ui");
    const runtimeExports = Object.keys(elements);
    for (const expectedExport of [
      "BUTTON_COMPATIBILITY",
      "BUTTON_TOKEN_REQUIREMENTS",
      "Button",
      "Checkbox",
      "DATA_TABLE_COMPATIBILITY",
      "DRUCHI_ELEMENTS_PACKAGE",
      "DataTable",
      "DatePicker",
      "DateRangePicker",
      "Description",
      "ErrorMessage",
      "FORMS_COMPATIBILITY",
      "FieldArray",
      "FieldGroup",
      "FileUpload",
      "Form",
      "FormField",
      "FormSection",
      "FormWizard",
      "Input",
      "Label",
      "Lookup",
      "RadioGroup",
      "RequiredIndicator",
      "Select",
      "Slider",
      "Switch",
      "Textarea",
      "ThemeProvider",
      "TimePicker",
      "useFormState",
      "useTheme"
    ]) {
      expect(runtimeExports).toContain(expectedExport);
    }
    expect(elements.Button).toBe(Button);
    expect(elements.Checkbox).toBe(Checkbox);
    expect(elements.DataTable).toBe(DataTable);
    expect(elements.DatePicker).toBe(DatePicker);
    expect(elements.DateRangePicker).toBe(DateRangePicker);
    expect(elements.Description).toBe(Description);
    expect(elements.ErrorMessage).toBe(ErrorMessage);
    expect(elements.FieldArray).toBe(FieldArray);
    expect(elements.FieldGroup).toBe(FieldGroup);
    expect(elements.FileUpload).toBe(FileUpload);
    expect(elements.Form).toBe(Form);
    expect(elements.FormField).toBe(FormField);
    expect(elements.FormSection).toBe(FormSection);
    expect(elements.FormWizard).toBe(FormWizard);
    expect(elements.Input).toBe(Input);
    expect(elements.Label).toBe(Label);
    expect(elements.Lookup).toBe(Lookup);
    expect(elements.RadioGroup).toBe(RadioGroup);
    expect(elements.RequiredIndicator).toBe(RequiredIndicator);
    expect(elements.Select).toBe(Select);
    expect(elements.Slider).toBe(Slider);
    expect(elements.Switch).toBe(Switch);
    expect(elements.Textarea).toBe(Textarea);
    expect(elements.TimePicker).toBe(TimePicker);
    expect(elements.useFormState).toBe(useFormState);
    expect(elements.DATA_TABLE_COMPATIBILITY).toBe(DATA_TABLE_COMPATIBILITY);
    expect(elements.FORMS_COMPATIBILITY).toBe(FORMS_COMPATIBILITY);
    expect(Object.keys(elements)).not.toContain("errorMessages");
    expect(Object.keys(elements)).not.toContain("DatePickerProps");
    expect(Object.keys(elements)).not.toContain("selectedRange");
    expect(Object.keys(elements)).not.toContain("FileUploadProps");
    expect(Object.keys(elements)).not.toContain("selectedFiles");
    expect(Object.keys(elements)).not.toContain("composeClassNames");
    expect(Object.keys(elements)).not.toContain("useTable");
    expect(Object.keys(elements)).not.toContain("ColumnDef");
  });

  it("renders a named native button with default variant, size, and type", () => {
    render(<Button>Save</Button>);
    const button = screen.getByRole("button", { name: "Save" });
    expect(button.tagName).toBe("BUTTON");
    expect(button.getAttribute("type")).toBe("button");
    expect(button.getAttribute("data-variant")).toBe("default");
    expect(button.getAttribute("data-size")).toBe("md");
    expect(button.className).toContain("inline-flex");
    expect(button.style.getPropertyValue("--eaos-button-background")).toBe("var(--color-primary)");
    expect(button.style.getPropertyValue("--eaos-button-foreground")).toBe("var(--color-primary-foreground)");
    expect(button.className).toContain("var(--eaos-button-background)");
    expect(button.className).not.toMatch(/#[0-9a-f]{3,8}/i);
    expect(button.className.split(/\s+/)).toContain("min-h-9");
    expect(button.className.split(/\s+/)).not.toContain("h-9");
    expect(button.style.fontSize).toBe("var(--eaos-button-text-size, 0.875rem)");
    expect(button.className).not.toContain("whitespace-nowrap");
  });

  it("applies every supported variant and size and keeps consumer class names", () => {
    const { rerender } = render(<Button variant="default" size="sm" className="consumer-extra">Save</Button>);
    for (const variant of variants) {
      for (const size of sizes) {
        rerender(<Button variant={variant} size={size} className="consumer-extra">Save</Button>);
        const button = screen.getByRole("button", { name: "Save" });
        expect(button.getAttribute("data-variant")).toBe(variant);
        expect(button.getAttribute("data-size")).toBe(size);
        expect(button.className).toContain("consumer-extra");
      }
    }
  });

  it("does not invoke the click callback when disabled", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(<Button disabled onClick={onClick}>Save</Button>);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(onClick).not.toHaveBeenCalled();
  });

  it("invokes the click callback when enabled", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(<Button onClick={onClick}>Save</Button>);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(onClick).toHaveBeenCalledTimes(1);
  });

  it("keeps native Enter and Space activation", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(<Button onClick={onClick}>Save</Button>);
    screen.getByRole("button", { name: "Save" }).focus();
    await user.keyboard("{Enter}");
    await user.keyboard(" ");
    expect(onClick).toHaveBeenCalledTimes(2);
  });
});
