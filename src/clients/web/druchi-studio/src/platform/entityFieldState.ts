export const fieldTypes = ["Text", "Integer", "Decimal", "Boolean", "Date", "DateTime", "Identifier"] as const;

/** Maximum Decimal precision from NumericFieldDeclaration.DecimalDefaultPrecision. */
export const decimalMaximumPrecision = 38;
/** Default scale from NumericFieldDeclaration.DefaultScale. */
export const numericDefaultScale = 6;
/** Maximum scale from NumericFieldDeclaration.MaximumScale. */
export const numericMaximumScale = 38;

export type FieldDataType = (typeof fieldTypes)[number];

export interface FieldDraft {
  declarationId: string;
  fieldId: string;
  displayLabel: string;
  dataType: string;
  required: boolean;
  nullable: boolean;
  financial: boolean;
  defaultDeclaration: string;
  calculated: boolean;
  readOnly: boolean;
  precision: string;
  scale: string;
  roundingPolicy: string;
}

export function blankField(): FieldDraft {
  return {
    declarationId: "",
    fieldId: "",
    displayLabel: "",
    dataType: "Text",
    required: true,
    nullable: false,
    financial: false,
    defaultDeclaration: "",
    calculated: false,
    readOnly: false,
    precision: "",
    scale: "",
    roundingPolicy: ""
  };
}

const entityNameMaxLength = 200;
const entityDescriptionMaxLength = 1000;

export function entityNameIssue(value: string) {
  const text = value.trim();
  if (text.length < 1 || text.length > entityNameMaxLength || hasUnsafeAuthoringText(text))
    return "Entity name is required and must be 200 characters or fewer, without control characters or connection material.";
  return null;
}

export function entityDescriptionIssue(value: string) {
  const text = value.trim();
  if (text.length > entityDescriptionMaxLength || hasUnsafeAuthoringText(text))
    return "Description must be 1000 characters or fewer and must not contain control characters or connection material.";
  return null;
}

function hasUnsafeAuthoringText(value: string) {
  for (let index = 0; index < value.length; index += 1) {
    if (value.charCodeAt(index) < 32)
      return true;
  }
  const probe = value.toLowerCase();
  return probe.includes("server=") || probe.includes("password=") || probe.includes("data source=") || probe.includes("initial catalog=") || probe.includes("user id=") || probe.includes("pwd=");
}

export function isStableIdentifier(value: string) {
  const text = value.trim();
  if (text.length < 3 || text.length > 64)
    return false;
  for (let index = 0; index < text.length; index += 1) {
    const character = text[index];
    const allowed = (character >= "a" && character <= "z") || (character >= "0" && character <= "9") || character === "-";
    if (!allowed || (index === 0 && character === "-"))
      return false;
  }
  return true;
}

export function distinctIdentifier(value: string, taken: Set<string>) {
  const base = value.trim() || "field";
  const stem = base.endsWith("-copy") ? base : `${base}-copy`;
  let candidate = stem.slice(0, 64);
  let suffix = 2;
  while (taken.has(candidate) || !isStableIdentifier(candidate)) {
    const ending = `-${suffix}`;
    candidate = `${stem.slice(0, 64 - ending.length)}${ending}`;
    suffix += 1;
  }
  return candidate;
}

export function cloneField(source: FieldDraft, fields: FieldDraft[]): FieldDraft {
  const fieldIds = new Set(fields.map(field => field.fieldId));
  const declarationIds = new Set(fields.map(field => field.declarationId));
  return {
    ...source,
    fieldId: distinctIdentifier(source.fieldId, fieldIds),
    declarationId: distinctIdentifier(source.declarationId || `${source.fieldId}-declaration`, declarationIds)
  };
}

export interface NumericCustomization {
  precision: boolean;
  scale: boolean;
}

export function numericCustomizationFromSaved(field: FieldDraft): NumericCustomization {
  return {
    precision: field.precision.trim().length > 0,
    scale: field.scale.trim().length > 0
  };
}

/** Studio authoring persists precision only for Decimal. Float and Double exist on the contract and are not in this editor. */
export function maximumNumericPrecision(dataType: string): number | null {
  return dataType === "Decimal" ? decimalMaximumPrecision : null;
}

export function supportedDefaultScale(precision: number): number {
  const bounded = Math.min(Math.max(Math.trunc(precision), 0), numericMaximumScale);
  return Math.min(numericDefaultScale, bounded);
}

/**
 * Fills Decimal precision and scale when the user has not customized them.
 * Saved or typed values stay in place. Non-numeric types are unchanged.
 */
export function withNumericDefaults(field: FieldDraft, customization: NumericCustomization): FieldDraft {
  const maximum = maximumNumericPrecision(field.dataType);
  if (maximum == null)
    return field;
  const next = { ...field };
  if (!customization.precision)
    next.precision = String(maximum);
  const parsed = Number(next.precision);
  const precision = Number.isInteger(parsed) && parsed >= 1 ? parsed : maximum;
  if (!customization.scale)
    next.scale = String(supportedDefaultScale(precision));
  return next;
}

export function numericScaleConstraint(field: FieldDraft, customization: NumericCustomization): string | null {
  if (maximumNumericPrecision(field.dataType) == null || customization.scale)
    return null;
  const precision = Number(field.precision);
  if (!Number.isInteger(precision) || precision < 1 || precision >= numericDefaultScale)
    return null;
  return `Scale cannot exceed precision. Decimal supports scale through ${precision}, so the default of ${numericDefaultScale} is reduced to ${supportedDefaultScale(precision)}.`;
}

export function fieldMetadataProfile(dataType: string) {
  return {
    numeric: dataType === "Decimal",
    financial: dataType === "Decimal",
    maximumPrecision: maximumNumericPrecision(dataType),
    defaultGuidance: defaultGuidance(dataType)
  };
}

function defaultGuidance(dataType: string) {
  switch (dataType) {
    case "Text":
      return "Optional text declaration. It is stored with the field and is not applied.";
    case "Integer":
      return "Optional whole number. It is stored with the field and is not applied.";
    case "Decimal":
      return "Optional decimal literal. Precision, scale, and rounding are stored with the field and are not applied here.";
    case "Boolean":
      return "Optional true or false. It is stored with the field and is not applied.";
    case "Date":
      return "Optional YYYY-MM-DD declaration. It is stored with the field and is not applied.";
    case "DateTime":
      return "Optional YYYY-MM-DDTHH:MM declaration. It is stored with the field and is not applied.";
    case "Identifier":
      return "Optional stable identifier. It is stored with the field and is not applied.";
    default:
      return "Leave this empty unless the data type has a supported default declaration.";
  }
}

export function incompatibleFieldProperties(field: FieldDraft): string[] {
  const issues: string[] = [];
  if (field.dataType !== "Decimal") {
    if (field.financial)
      issues.push("Financial applies only to Decimal.");
    if (field.precision.trim())
      issues.push(`Precision ${field.precision.trim()} applies only to Decimal.`);
    if (field.scale.trim())
      issues.push(`Scale ${field.scale.trim()} applies only to Decimal.`);
    if (field.roundingPolicy.trim())
      issues.push(`Rounding policy ${field.roundingPolicy.trim()} applies only to Decimal.`);
  }
  if (field.defaultDeclaration.trim() && !defaultMatchesType(field.dataType, field.defaultDeclaration.trim()))
    issues.push(`Default value "${field.defaultDeclaration.trim()}" is not valid for ${field.dataType}.`);
  return issues;
}

export function clearIncompatibleProperties(field: FieldDraft): FieldDraft {
  const next = { ...field };
  if (next.dataType !== "Decimal") {
    next.financial = false;
    next.precision = "";
    next.scale = "";
    next.roundingPolicy = "";
  }
  if (next.defaultDeclaration.trim() && !defaultMatchesType(next.dataType, next.defaultDeclaration.trim()))
    next.defaultDeclaration = "";
  return next;
}

export function validateField(field: FieldDraft, others: FieldDraft[]): string[] {
  const issues: string[] = [];
  if (!isStableIdentifier(field.fieldId))
    issues.push("Field name must be a stable identifier of 3 to 64 lowercase letters, digits, or hyphens.");
  if (!isStableIdentifier(field.declarationId))
    issues.push("Declaration id must be a stable identifier of 3 to 64 lowercase letters, digits, or hyphens.");
  if (!field.displayLabel.trim())
    issues.push("Display label is required.");
  if ((fieldTypes as readonly string[]).indexOf(field.dataType) < 0)
    issues.push("Data type is not one of the supported field types.");
  if (others.some(item => item.fieldId.trim() === field.fieldId.trim()))
    issues.push("Field name must be unique within the entity.");
  if (others.some(item => item.declarationId.trim() === field.declarationId.trim()))
    issues.push("Declaration id must be unique within the entity.");
  if (field.calculated && field.readOnly)
    issues.push("A calculated field cannot be read-only.");
  issues.push(...incompatibleFieldProperties(field));
  if (field.dataType === "Decimal") {
    if (field.precision.trim() && !isWholeNumber(field.precision, 1, decimalMaximumPrecision))
      issues.push(`Decimal precision must be a whole number from 1 through ${decimalMaximumPrecision}.`);
    if (field.scale.trim() && !isWholeNumber(field.scale, 0, numericMaximumScale))
      issues.push(`Decimal scale must be a whole number from 0 through ${numericMaximumScale}.`);
    if (field.precision.trim() && field.scale.trim() && isWholeNumber(field.precision, 1, decimalMaximumPrecision) && isWholeNumber(field.scale, 0, numericMaximumScale) && Number(field.scale) > Number(field.precision))
      issues.push("Decimal scale must not exceed precision.");
  }
  return issues;
}

function defaultMatchesType(dataType: string, value: string) {
  switch (dataType) {
    case "Text":
      return !hasControlCharacter(value);
    case "Integer":
      return /^-?\d+$/.test(value);
    case "Decimal":
      return /^-?\d+(\.\d+)?$/.test(value);
    case "Boolean":
      return value === "true" || value === "false";
    case "Date":
      return /^\d{4}-\d{2}-\d{2}$/.test(value);
    case "DateTime":
      return /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2})?$/.test(value);
    case "Identifier":
      return isStableIdentifier(value);
    default:
      return false;
  }
}

function isWholeNumber(value: string, minimum: number, maximum: number) {
  if (!/^\d+$/.test(value.trim()))
    return false;
  const parsed = Number(value);
  return parsed >= minimum && parsed <= maximum;
}

function hasControlCharacter(value: string) {
  for (const character of value) {
    const code = character.charCodeAt(0);
    if (code < 32 || code === 127)
      return true;
  }
  return false;
}
