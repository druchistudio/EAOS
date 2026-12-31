export type DruChiElementVariant = "default" | "secondary" | "outline" | "ghost" | "success" | "danger" | "info";

export interface DruChiElementProps {
  id?: string;
  className?: string;
  disabled?: boolean;
}

export const EAOS_UI_PACKAGE = "@eaos/ui";
/** @deprecated Use EAOS_UI_PACKAGE. */
export const DRUCHI_ELEMENTS_PACKAGE = EAOS_UI_PACKAGE;

export { ELEMENT_ADAPTERS, getElementAdapter } from "./element-adapters";
export type { ElementAdapterDefinition } from "./element-adapters";
export { UIRenderer } from "./ui-renderer";
export type { UIElementManifestNode } from "./ui-renderer";

export { Button } from "./button";
export type { ButtonProps } from "./button";
export { BUTTON_COMPATIBILITY } from "./button-compatibility";
export { DATA_TABLE_COMPATIBILITY } from "./data-table-compatibility";
export { FORMS_COMPATIBILITY } from "./forms-compatibility";
export { BUTTON_TOKEN_REQUIREMENTS, ThemeProvider, useTheme } from "./theme-context";
export type { ThemeContextValue } from "./theme-context";
export { DataTable } from "./data-table";
export { useFormState } from "./form-state";
export { Input } from "./input";
export type { InputProps, InputType } from "./input";
export { DatePicker } from "./date-picker";
export type { DatePickerProps } from "./date-picker";
export { TimePicker } from "./time-picker";
export type { TimePickerProps } from "./time-picker";
export { DateRangePicker } from "./date-range-picker";
export type { DateRangePickerProps, DateRangeValue } from "./date-range-picker";
export { FileUpload } from "./file-upload";
export type { FileUploadMultipleProps, FileUploadProps, FileUploadSingleProps, FileUploadValue } from "./file-upload";
export { Textarea } from "./textarea";
export type { TextareaProps } from "./textarea";
export { Select } from "./select";
export type { SelectProps } from "./select";
export { Lookup } from "./lookup";
export type { LookupOption, LookupProps } from "./lookup";
export { Checkbox } from "./checkbox";
export type { CheckboxProps } from "./checkbox";
export { RadioGroup } from "./radio";
export type { RadioGroupProps, RadioOption } from "./radio";
export { Switch } from "./switch";
export type { SwitchProps } from "./switch";
export { Slider } from "./slider";
export type { SliderProps } from "./slider";
export { Label } from "./label";
export type { LabelProps } from "./label";
export { Description } from "./description";
export type { DescriptionProps } from "./description";
export { ErrorMessage } from "./error-message";
export type { ErrorMessageContent, ErrorMessageProps } from "./error-message";
export { RequiredIndicator } from "./required-indicator";
export type { RequiredIndicatorProps } from "./required-indicator";
export { FormField } from "./form-field";
export type { FormFieldControlProps, FormFieldProps } from "./form-field";
export { Form } from "./form";
export type { FormProps } from "./form";
export { FieldGroup } from "./field-group";
export type { FieldGroupProps } from "./field-group";
export { FieldArray } from "./field-array";
export type { FieldArrayApi, FieldArrayProps } from "./field-array";
export { FormSection } from "./form-section";
export type { FormSectionProps } from "./form-section";
export { FormWizard } from "./form-wizard";
export type { FormWizardApi, FormWizardProps, FormWizardStatus, FormWizardStep } from "./form-wizard";

export type {
  DataTableAlign,
  DataTableCellContext,
  DataTableColumn,
  DataTableError,
  DataTableFilterOption,
  DataTableFilterVariant,
  DataTableFooterContext,
  DataTableHeaderContext,
  DataTableMode,
  DataTablePaginationState,
  DataTableProps,
  DataTableRowSelectionState,
  DataTableSort,
  DataTableSortingState
} from "./data-table-types";
export type {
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
} from "./form-types";
export type { FieldBinding, UseFormStateOptions, UseFormStateResult } from "./form-state";

export {
  Dialog, AlertDialog, Tooltip, DropdownMenu, DropdownMenuItem, Tabs, TabsList, TabsTrigger, TabsContent, Accordion, AccordionItem, AccordionTrigger, AccordionContent
} from "./primitives";
export type {
  DialogProps, AlertDialogProps, TooltipProps, DropdownMenuProps, DropdownMenuItemProps, TabsProps, TabsListProps, TabsTriggerProps, TabsContentProps, AccordionProps, AccordionItemProps
} from "./primitives";

export {
  DEFAULT_TYPOGRAPHY_ROLES,
  TYPOGRAPHY_BASE_SIZE,
  TYPOGRAPHY_LOCAL_STORAGE_KEY,
  TYPOGRAPHY_MAX_REM,
  TYPOGRAPHY_MIN_REM,
  TYPOGRAPHY_ROLE_IDS,
  TYPOGRAPHY_SETTING_CATEGORY,
  TYPOGRAPHY_SETTING_KEY,
  TYPOGRAPHY_SETTING_SCHEMA_VERSION,
  TYPOGRAPHY_STEP_REM,
  TYPOGRAPHY_THEME_ROLE_MAP,
  Typography,
  TypographyProvider,
  TypographySettings,
  isTypographyRoleId,
  normalizeTypographySize,
  useTypographyRole,
  validateTypographyOverrides
} from "./typography";
export type {
  TypographyContextValue,
  TypographyProps,
  TypographyRoleDefinition,
  TypographyRoleId,
  TypographyRoleOverrides,
  TypographySettingsProps
} from "./typography";
