import { TOKEN_CONTRACT_VERSION } from "@eaos/design-tokens";

/**
 * Static compatibility record for the forms surface delivered in DEV-003F.
 * Values describe the public contract verified in this package. They are not
 * a runtime form engine and they do not add support for other frameworks.
 */
export const FORMS_COMPATIBILITY = {
  id: "Forms",
  package: "@eaos/ui",
  introducedVersion: "0.1.0",
  compatibilityVersion: "1",
  reactPeer: "^19.0.0",
  verifiedReact: "19.3.1",
  verifiedTypeScript: "7.0.2",
  runtime: "useFormState",
  components: [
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
  ],
  validation: {
    modes: ["change", "blur", "submit"],
    synchronous: true,
    asynchronous: true,
    formLevel: true,
    staleResults: "A result applies only while its run id is current. AbortSignal is passed to the validator. Ignoring that signal cannot apply a stale result."
  },
  controlledValues: "An explicit value wins over FieldBinding. Text stays a string. Checkbox and Switch stay booleans. Date and time stay native input strings. A reversed date range stays in the entered order.",
  fieldBinding: ["name", "value", "onValueChange", "onBlur"],
  nativeControls: [
    "input",
    "textarea",
    "select",
    "input type=date",
    "input type=time",
    "input type=file",
    "fieldset",
    "button"
  ],
  themeProvider: "Form controls do not call useTheme. Text-entry focus uses a 2px var(--color-focus) border from an ancestor ThemeProvider (no extra ring). Choice controls keep a focus-visible ring. Admin and CMS are separate provider roots.",
  contexts: ["admin", "cms"],
  minimumTokenContract: TOKEN_CONTRACT_VERSION,
  requiredTokenKeys: ["color.background", "color.input", "color.focus", "color.primary"],
  limitations: [
    "React peer is ^19.0.0. The Studio suite verified React 19.3.1 and TypeScript 7.0.2. Other versions are not claimed.",
    "No third-party form or validation library.",
    "No calendar library and no upload transport.",
    "Required files use application validation. The native required attribute is not set on the file input.",
    "Removing a focused caller-rendered FieldArray control leaves focus on document.body.",
    "Server issues are supplied by the application. This package does not call an API.",
    "Screen-reader announcements, computed contrast, native file-dialog operation, and real-browser keyboard behavior for select, date, and time were not verified."
  ],
  deprecation: "none",
  breakingChange: "none"
} as const;
