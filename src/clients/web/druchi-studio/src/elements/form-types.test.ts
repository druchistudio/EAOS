import { describe, expect, it } from "vitest";
import * as elements from "@eaos/ui";
import type {
  AsyncValidationResult,
  FieldIssue,
  FieldPath,
  FieldState,
  FieldValidationResult,
  FormState,
  ValidateForm,
  ServerFieldIssues,
  SyncValidateField,
  ValidateField,
  ValidationContext,
  ValidationMode,
  ValidationResult
} from "@eaos/ui";

type EmailValue = FieldState<string>["value"];
type EmailValuePreserved = [EmailValue] extends [string] ? ([string] extends [EmailValue] ? true : false) : false;
type CountValue = FieldState<number>["value"];
type CountValuePreserved = [CountValue] extends [number] ? ([number] extends [CountValue] ? true : false) : false;
type InitialValueSeparate = FieldState<string> extends {
  readonly value: string;
  readonly initialValue: string;
}
  ? true
  : false;
type FieldStateFields = FieldState<boolean> extends {
  readonly value: boolean;
  readonly initialValue: boolean;
  readonly dirty: boolean;
  readonly touched: boolean;
  readonly pending: boolean;
  readonly issues: readonly FieldIssue[];
}
  ? true
  : false;
type IssueFields = [keyof FieldIssue] extends ["path" | "code" | "message"]
  ? ["path" | "code" | "message"] extends [keyof FieldIssue]
    ? true
    : false
  : false;
type CompleteIssue = { readonly path: FieldPath; readonly code: string; readonly message: string } extends FieldIssue ? true : false;
type MissingMessageRejected = { readonly path: FieldPath; readonly code: string } extends FieldIssue ? false : true;
type MultipleIssues = FieldState<string>["issues"] extends readonly FieldIssue[] ? true : false;
type FormFields = FormState<{ email: string }> extends {
  readonly values: { email: string };
  readonly dirty: boolean;
  readonly submitting: boolean;
  readonly submitted: boolean;
  readonly validating: boolean;
  readonly issues: Readonly<Partial<Record<FieldPath, readonly FieldIssue[]>>>;
}
  ? true
  : false;
type FormValuesPreserved = FormState<{ email: string; age: number }>["values"] extends { email: string; age: number } ? true : false;
type SyncResult = readonly FieldIssue[] extends ValidationResult ? true : false;
type AsyncResult = Promise<ValidationResult> extends AsyncValidationResult ? true : false;
type EitherResult = ValidationResult extends FieldValidationResult
  ? AsyncValidationResult extends FieldValidationResult
    ? true
    : false
  : false;
type ValidatorSignature = ValidateField<string> extends (
  value: string,
  context: ValidationContext
) => FieldValidationResult
  ? true
  : false;
type SignalOptional = ValidationContext extends { readonly path: FieldPath; readonly signal?: AbortSignal } ? true : false;
type ModeExact = [ValidationMode] extends ["change" | "blur" | "submit"]
  ? ["change" | "blur" | "submit"] extends [ValidationMode]
    ? true
    : false
  : false;
type InputModeRejected = "input" extends ValidationMode ? false : true;
type NestedCity = "address.city" extends FieldPath ? true : false;
type NestedItem = "items.0.name" extends FieldPath ? true : false;
type ServerIssues = ServerFieldIssues extends readonly FieldIssue[] ? true : false;
type SyncIsImmediate = [ReturnType<SyncValidateField<string>>] extends [ValidationResult]
  ? [ValidationResult] extends [ReturnType<SyncValidateField<string>>]
    ? true
    : false
  : false;
type PromiseIsNotSync = ((value: string, context: ValidationContext) => Promise<ValidationResult>) extends SyncValidateField<string> ? false : true;
type FormValidatorAcceptsEither = ValidateForm<{ email: string }> extends (
  values: { email: string },
  context: { readonly signal?: AbortSignal }
) => FieldValidationResult
  ? true
  : false;
type RuntimeHasNoFormValue = "FieldIssue" extends keyof typeof elements ? false : true;
type RuntimeHasNoTanStack = "useTable" extends keyof typeof elements
  ? false
  : "ColumnDef" extends keyof typeof elements
    ? false
    : true;
type RuntimeHasNoValidator = "z" extends keyof typeof elements
  ? false
  : "Yup" extends keyof typeof elements
    ? false
    : "zodResolver" extends keyof typeof elements
      ? false
      : true;

const emailValuePreserved: EmailValuePreserved = true;
const countValuePreserved: CountValuePreserved = true;
const initialValueSeparate: InitialValueSeparate = true;
const fieldStateFields: FieldStateFields = true;
const issueFields: IssueFields = true;
const completeIssue: CompleteIssue = true;
const missingMessageRejected: MissingMessageRejected = true;
const multipleIssues: MultipleIssues = true;
const formFields: FormFields = true;
const formValuesPreserved: FormValuesPreserved = true;
const syncResult: SyncResult = true;
const asyncResult: AsyncResult = true;
const eitherResult: EitherResult = true;
const validatorSignature: ValidatorSignature = true;
const signalOptional: SignalOptional = true;
const modeExact: ModeExact = true;
const inputModeRejected: InputModeRejected = true;
const nestedCity: NestedCity = true;
const nestedItem: NestedItem = true;
const serverIssues: ServerIssues = true;
const syncIsImmediate: SyncIsImmediate = true;
const promiseIsNotSync: PromiseIsNotSync = true;
const formValidatorAcceptsEither: FormValidatorAcceptsEither = true;
const runtimeHasNoFormValue: RuntimeHasNoFormValue = true;
const runtimeHasNoTanStack: RuntimeHasNoTanStack = true;
const runtimeHasNoValidator: RuntimeHasNoValidator = true;

const cityPath = "address.city" satisfies FieldPath;
const itemPath = "items.0.name" satisfies FieldPath;
const syncValidator = (() => []) satisfies ValidateField<string>;
const asyncValidator = (() => Promise.resolve([])) satisfies ValidateField<string>;

void emailValuePreserved;
void countValuePreserved;
void initialValueSeparate;
void fieldStateFields;
void issueFields;
void completeIssue;
void missingMessageRejected;
void multipleIssues;
void formFields;
void formValuesPreserved;
void syncResult;
void asyncResult;
void eitherResult;
void validatorSignature;
void signalOptional;
void modeExact;
void inputModeRejected;
void nestedCity;
void nestedItem;
void serverIssues;
void syncIsImmediate;
void promiseIsNotSync;
void formValidatorAcceptsEither;
void runtimeHasNoFormValue;
void runtimeHasNoTanStack;
void runtimeHasNoValidator;
void cityPath;
void itemPath;
void syncValidator;
void asyncValidator;

describe("Form public types", () => {
  it("keeps form types and third-party validators off the public runtime", () => {
    expect(Object.keys(elements).sort()).toEqual([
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
    ]);
    expect(Object.keys(elements)).not.toContain("FieldIssue");
    expect(Object.keys(elements)).not.toContain("DatePickerProps");
    expect(Object.keys(elements)).not.toContain("TimePickerProps");
    expect(Object.keys(elements)).not.toContain("DateRangePickerProps");
    expect(Object.keys(elements)).not.toContain("DateRangeValue");
    expect(Object.keys(elements)).not.toContain("FileUploadProps");
    expect(Object.keys(elements)).not.toContain("FileUploadSingleProps");
    expect(Object.keys(elements)).not.toContain("FileUploadMultipleProps");
    expect(Object.keys(elements)).not.toContain("FileUploadValue");
    expect(Object.keys(elements)).not.toContain("useTable");
    expect(Object.keys(elements)).not.toContain("zodResolver");
  });
});
