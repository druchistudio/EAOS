import type { LucideIcon } from "lucide-react";
import {
  Activity, ArrowRight, BadgeCheck, Blocks, BookOpen, Check, ChevronDown,
  ChevronRight, CircleHelp, Component, CreditCard, FormInput, Grid2X2,
  Layers3, Menu, MousePointer2, PanelTop, ShieldCheck, SlidersHorizontal,
  Table2
} from "lucide-react";

export const ELEMENT_CATEGORIES = [
  "Actions",
  "Layout & surfaces",
  "Navigation",
  "Forms & inputs",
  "Data display",
  "Feedback & status",
  "Overlays & menus",
  "Utilities"
] as const;

export type ElementCategory = (typeof ELEMENT_CATEGORIES)[number];
export type CatalogueReadiness = "Public export" | "Pattern candidate" | "Planned concept";
export type PreviewFidelity =
  | "Package-backed interactive"
  | "Package-backed static"
  | "Illustrative interactive"
  | "Illustrative static"
  | "Placeholder"
  | "None";

export interface ContentEditorCatalogueMetadata {
  /** Exact schema identity is intentionally unset until a governed schema is registered. */
  readonly contentSchemaRef: string | null;
  readonly contentSchemaVersion: string | null;
  /** Allowlisted paths only; never infer editable paths from React props. */
  readonly editableContentPaths: readonly string[];
  /** Unconfigured is distinct from an explicit allow or deny decision. */
  readonly tenantEditable: "allowed" | "restricted" | "unconfigured";
  readonly contentEditorGroup: string | null;
  readonly mediaCapabilities: readonly string[];
  readonly compositionCapabilities: readonly string[];
}

export interface ElementCatalogueEntry {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly category: ElementCategory;
  readonly readiness: CatalogueReadiness;
  readonly exportName: string | null;
  readonly familyExports: readonly string[];
  readonly previewFidelity: PreviewFidelity;
  readonly icon: LucideIcon;
  readonly tags: readonly string[];
  readonly contentEditor: ContentEditorCatalogueMetadata;
}

const contentEditorPending: ContentEditorCatalogueMetadata = {
  contentSchemaRef: null,
  contentSchemaVersion: null,
  editableContentPaths: [],
  tenantEditable: "unconfigured",
  contentEditorGroup: null,
  mediaCapabilities: [],
  compositionCapabilities: []
};

function exported(
  id: string,
  name: string,
  description: string,
  category: ElementCategory,
  exportName: string,
  icon: LucideIcon,
  tags: readonly string[],
  previewFidelity: PreviewFidelity = "Placeholder",
  familyExports: readonly string[] = []
): ElementCatalogueEntry {
  return {
    id, name, description, category, readiness: "Public export",
    exportName, familyExports, previewFidelity, icon, tags,
    contentEditor: contentEditorPending
  };
}

function concept(
  id: string,
  name: string,
  description: string,
  category: ElementCategory,
  icon: LucideIcon,
  tags: readonly string[],
  readiness: "Pattern candidate" | "Planned concept" = "Planned concept"
): ElementCatalogueEntry {
  return {
    id, name, description, category, readiness, exportName: null,
    familyExports: [], previewFidelity: "None", icon, tags,
    contentEditor: contentEditorPending
  };
}

/**
 * Canonical Studio catalogue metadata.
 *
 * Public export names are verified against @eaos/ui/src/index.ts. A public
 * export does not imply design-system compliance or production readiness.
 * Content Editor schemas remain references and are deliberately unconfigured
 * until registered by the governed content-schema workflow.
 */
export const ELEMENT_CATALOGUE: readonly ElementCatalogueEntry[] = [
  exported("button", "Button", "Trigger an action or submit a form with clear visual hierarchy.", "Actions", "Button", MousePointer2, ["action", "interactive", "primary"], "Package-backed interactive"),
  concept("button-group", "Button Group", "Present related actions together with consistent spacing.", "Actions", Blocks, ["action", "group"]),
  concept("split-button", "Split Button", "Combine a primary action with a menu of alternatives.", "Actions", ChevronDown, ["action", "menu"]),
  concept("card", "Card", "Group related content into a flexible, scannable surface.", "Layout & surfaces", PanelTop, ["surface", "container"], "Pattern candidate"),
  exported("accordion", "Accordion", "Show and hide related content in expandable sections.", "Layout & surfaces", "Accordion", SlidersHorizontal, ["disclosure", "collapsible"], "Package-backed interactive", ["AccordionItem", "AccordionTrigger", "AccordionContent"]),
  exported("tabs", "Tabs", "Switch between related views without leaving the page.", "Navigation", "Tabs", Grid2X2, ["navigation", "views"], "Package-backed interactive", ["TabsList", "TabsTrigger", "TabsContent"]),
  exported("dropdown-menu", "Dropdown Menu", "Reveal a compact list of contextual commands.", "Overlays & menus", "DropdownMenu", Menu, ["menu", "actions"], "Package-backed interactive", ["DropdownMenuItem"]),
  concept("breadcrumb", "Breadcrumb", "Show the current location in a navigable hierarchy.", "Navigation", ChevronRight, ["navigation", "hierarchy"]),
  exported("input", "Input", "Collect a single line of text with clear labels and states.", "Forms & inputs", "Input", FormInput, ["form", "text"], "Package-backed interactive"),
  exported("select", "Select", "Choose one value from a list of available options.", "Forms & inputs", "Select", CircleHelp, ["form", "choice"], "Package-backed interactive"),
  exported("checkbox", "Checkbox", "Select one or more options from a set.", "Forms & inputs", "Checkbox", Check, ["form", "selection"], "Package-backed interactive"),
  exported("switch", "Switch", "Toggle an immediate on or off setting.", "Forms & inputs", "Switch", Activity, ["form", "toggle"], "Package-backed interactive"),
  exported("data-table", "Data Table", "Organize records with sorting, filtering and selection.", "Data display", "DataTable", Table2, ["table", "records"], "Package-backed interactive"),
  concept("stat-card", "Stat Card", "Surface a key metric with supporting context.", "Data display", CreditCard, ["metric", "dashboard"], "Pattern candidate"),
  concept("alert", "Alert", "Communicate important status and contextual information.", "Feedback & status", CircleHelp, ["status", "message"]),
  exported("tooltip", "Tooltip", "Provide concise context on hover or keyboard focus.", "Overlays & menus", "Tooltip", BookOpen, ["hint", "accessibility"], "Package-backed interactive"),
  concept("progress", "Progress", "Show completion state for an ongoing task.", "Feedback & status", ArrowRight, ["status", "loading"]),
  exported("dialog", "Dialog", "Focus attention on a task with a modal workspace.", "Overlays & menus", "Dialog", Layers3, ["modal", "overlay"], "Package-backed interactive"),
  exported("alert-dialog", "Alert Dialog", "Request confirmation before a consequential action.", "Overlays & menus", "AlertDialog", ShieldCheck, ["confirmation", "modal"], "Package-backed interactive"),
  exported("date-picker", "Date Picker", "Choose a date using a governed date input.", "Forms & inputs", "DatePicker", FormInput, ["form", "date"], "Package-backed interactive"),
  exported("time-picker", "Time Picker", "Choose a time value using a dedicated control.", "Forms & inputs", "TimePicker", FormInput, ["form", "time"], "Package-backed interactive"),
  exported("date-range-picker", "Date Range Picker", "Choose a start and end date as one range.", "Forms & inputs", "DateRangePicker", FormInput, ["form", "date", "range"], "Package-backed interactive"),
  exported("file-upload", "File Upload", "Select one or more files subject to declared constraints.", "Forms & inputs", "FileUpload", Component, ["form", "media", "file"], "Package-backed interactive"),
  exported("textarea", "Textarea", "Collect multi-line text content.", "Forms & inputs", "Textarea", FormInput, ["form", "text", "multiline"], "Package-backed interactive"),
  exported("lookup", "Lookup", "Search and select a canonical referenced record.", "Forms & inputs", "Lookup", CircleHelp, ["form", "search", "reference"], "Package-backed interactive"),
  exported("radio-group", "Radio Group", "Choose exactly one option from a defined set.", "Forms & inputs", "RadioGroup", Check, ["form", "choice"], "Package-backed interactive"),
  exported("slider", "Slider", "Choose a numeric value within a defined range.", "Forms & inputs", "Slider", SlidersHorizontal, ["form", "numeric"], "Package-backed interactive"),
  exported("label", "Label", "Provide an accessible name for a form control.", "Forms & inputs", "Label", FormInput, ["form", "accessibility"], "Package-backed static"),
  exported("description", "Description", "Provide supporting instructions for a form field.", "Forms & inputs", "Description", BookOpen, ["form", "helper-text"], "Package-backed static"),
  exported("error-message", "Error Message", "Present validation feedback associated with a field.", "Feedback & status", "ErrorMessage", CircleHelp, ["form", "validation"], "Package-backed static"),
  exported("required-indicator", "Required Indicator", "Identify required form fields accessibly.", "Forms & inputs", "RequiredIndicator", BadgeCheck, ["form", "accessibility"], "Package-backed static"),
  exported("form-field", "Form Field", "Compose a control with its label, description and error state.", "Forms & inputs", "FormField", FormInput, ["form", "composition"], "Package-backed interactive"),
  exported("form", "Form", "Coordinate form submission and validation state.", "Forms & inputs", "Form", FormInput, ["form", "composition"], "Package-backed interactive"),
  exported("field-group", "Field Group", "Group related controls under a shared legend.", "Forms & inputs", "FieldGroup", FormInput, ["form", "composition"], "Package-backed interactive"),
  exported("field-array", "Field Array", "Represent repeatable groups of form fields.", "Forms & inputs", "FieldArray", FormInput, ["form", "repeatable"], "Package-backed interactive"),
  exported("form-section", "Form Section", "Organize a form into titled content sections.", "Forms & inputs", "FormSection", FormInput, ["form", "composition"], "Package-backed interactive"),
  exported("form-wizard", "Form Wizard", "Guide users through a multi-step form workflow.", "Forms & inputs", "FormWizard", FormInput, ["form", "workflow"], "Package-backed interactive")
];

export const ELEMENT_CATALOGUE_COUNTS = {
  total: ELEMENT_CATALOGUE.length,
  publicExports: ELEMENT_CATALOGUE.filter(item => item.readiness === "Public export").length,
  patternCandidates: ELEMENT_CATALOGUE.filter(item => item.readiness === "Pattern candidate").length,
  plannedConcepts: ELEMENT_CATALOGUE.filter(item => item.readiness === "Planned concept").length,
  categories: ELEMENT_CATEGORIES.length
} as const;

export function previewFidelityLabel(fidelity: PreviewFidelity): string {
  return fidelity;
}
