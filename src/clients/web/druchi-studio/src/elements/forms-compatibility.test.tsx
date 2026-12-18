import { describe, expect, it } from "vitest";
import { FORMS_COMPATIBILITY } from "@eaos/ui";

describe("Forms compatibility", () => {
  it("publishes a static record for the implemented forms surface", () => {
    expect(FORMS_COMPATIBILITY.id).toBe("Forms");
    expect(FORMS_COMPATIBILITY.package).toBe("@eaos/ui");
    expect(FORMS_COMPATIBILITY.introducedVersion).toBe("0.1.0");
    expect(FORMS_COMPATIBILITY.compatibilityVersion).toBe("1");
    expect(FORMS_COMPATIBILITY.reactPeer).toBe("^19.0.0");
    expect(FORMS_COMPATIBILITY.verifiedReact).toBe("19.3.1");
    expect(FORMS_COMPATIBILITY.verifiedTypeScript).toBe("7.0.2");
    expect(FORMS_COMPATIBILITY.runtime).toBe("useFormState");
    expect(FORMS_COMPATIBILITY.components).toEqual([
      "useFormState",
      "Form",
      "FieldGroup",
      "FieldArray",
      "FormSection",
      "FormWizard",
      "Input",
      "Textarea",
      "Select",
      "Lookup",
      "Checkbox",
      "RadioGroup",
      "Switch",
      "Label",
      "Description",
      "ErrorMessage",
      "RequiredIndicator",
      "FormField",
      "DatePicker",
      "TimePicker",
      "DateRangePicker",
      "FileUpload"
    ]);
    expect(FORMS_COMPATIBILITY.validation.modes).toEqual(["change", "blur", "submit"]);
    expect(FORMS_COMPATIBILITY.validation.synchronous).toBe(true);
    expect(FORMS_COMPATIBILITY.validation.asynchronous).toBe(true);
    expect(FORMS_COMPATIBILITY.validation.formLevel).toBe(true);
    expect(FORMS_COMPATIBILITY.validation.staleResults).toContain("AbortSignal");
    expect(FORMS_COMPATIBILITY.controlledValues).toContain("explicit value");
    expect(FORMS_COMPATIBILITY.fieldBinding).toEqual(["name", "value", "onValueChange", "onBlur"]);
    expect(FORMS_COMPATIBILITY.nativeControls).toContain("input type=file");
    expect(FORMS_COMPATIBILITY.themeProvider).toContain("useTheme");
    expect(FORMS_COMPATIBILITY.contexts).toEqual(["admin", "cms"]);
    expect(FORMS_COMPATIBILITY.minimumTokenContract).toBe("1");
    expect(FORMS_COMPATIBILITY.requiredTokenKeys).toEqual([
      "color.background",
      "color.input",
      "color.focus",
      "color.primary"
    ]);
    expect(FORMS_COMPATIBILITY.limitations.join(" ")).toContain("document.body");
    expect(FORMS_COMPATIBILITY.limitations.join(" ")).toContain("not verified");
    expect(FORMS_COMPATIBILITY.deprecation).toBe("none");
    expect(FORMS_COMPATIBILITY.breakingChange).toBe("none");
    expect(valuesAreData(FORMS_COMPATIBILITY)).toBe(true);
  });
});

function valuesAreData(value: unknown): boolean {
  if (typeof value === "function") return false;
  if (Array.isArray(value)) return value.every(valuesAreData);
  if (value !== null && typeof value === "object") return Object.values(value).every(valuesAreData);
  return true;
}
