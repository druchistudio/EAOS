import type { AppConfigurationWrite, ScopeType, ValueType } from "../services/appConfigurationApi";

export interface ConfigurationForm {
  label: string;
  key: string;
  scopeType: ScopeType;
  scopeId: string;
  valueType: ValueType;
  value: string;
  schemaVersion: string;
  description: string;
  category: string;
}

export interface FieldValidationError {
  field: string;
  message: string;
}

const keyPattern = /^(?:[a-z][a-zA-Z0-9]*)(?:\.[a-z][a-zA-Z0-9]*)*$/;
const scopeIdPattern = /^[a-z][a-z0-9-]{0,63}$/;
const integerPattern = /^-?(?:0|[1-9][0-9]{0,18})$/;
const decimalPattern = /^-?(?:0|[1-9][0-9]*)(?:\.[0-9]{1,28})?$/;
const dateTimePattern = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+-]\d{2}:\d{2})$/;

export function emptyConfigurationForm(): ConfigurationForm {
  return {
    label: "",
    key: "",
    scopeType: "Application",
    scopeId: "",
    valueType: "String",
    value: "",
    schemaVersion: "1",
    description: "",
    category: ""
  };
}

export function validateConfigurationForm(form: ConfigurationForm): FieldValidationError[] {
  const errors: FieldValidationError[] = [];
  const label = form.label.trim();
  if (!label || label.length > 200)
    errors.push({ field: "label", message: "Label is required and must be 200 characters or fewer." });
  if (!keyPattern.test(form.key) || form.key.length > 200)
    errors.push({ field: "key", message: "Key must use lower-camel dot notation without whitespace or separators such as _, /, \\, or :." });
  if (form.scopeType === "Application") {
    if (form.scopeId.trim())
      errors.push({ field: "scopeId", message: "Application scope does not accept a scope id." });
  } else if (!scopeIdPattern.test(form.scopeId.trim())) {
    errors.push({ field: "scopeId", message: "Module, feature and plugin scope require a lowercase scope id." });
  }
  if (form.description.trim().length > 1000)
    errors.push({ field: "description", message: "Description must be 1000 characters or fewer." });
  if (form.category.trim().length > 100)
    errors.push({ field: "category", message: "Category must be 100 characters or fewer." });

  const schemaVersion = Number(form.schemaVersion);
  if (!/^[1-9][0-9]*$/.test(form.schemaVersion.trim()) || schemaVersion > 1_000_000)
    errors.push({ field: "schemaVersion", message: "Schema version must be a positive integer." });

  if (form.valueType === "SecretReference") {
    errors.push({ field: "valueType", message: "Secret management is not available in this increment. A secret reference cannot be created or edited here." });
    return errors;
  }

  errors.push(...validateValue(form.valueType, form.value));
  return errors;
}

export function toConfigurationWrite(form: ConfigurationForm): AppConfigurationWrite {
  const write: AppConfigurationWrite = {
    scopeType: form.scopeType,
    key: form.key.trim(),
    valueType: form.valueType,
    schemaVersion: Number(form.schemaVersion),
    label: form.label.trim(),
    value: toApiValue(form.valueType, form.value)
  };
  if (form.scopeType !== "Application")
    write.scopeId = form.scopeId.trim();
  if (form.description.trim())
    write.description = form.description.trim();
  if (form.category.trim())
    write.category = form.category.trim();
  return write;
}

function validateValue(valueType: ValueType, value: string): FieldValidationError[] {
  switch (valueType) {
    case "String":
      if (value.length > 4000 || value.includes("\0"))
        return [{ field: "value", message: "String values must be 4000 characters or fewer and cannot contain null bytes." }];
      return [];
    case "Boolean":
      return value === "true" || value === "false" ? [] : [{ field: "value", message: "Boolean values must be true or false." }];
    case "Integer":
      return integerPattern.test(value.trim()) && value.trim() !== "-0"
        ? []
        : [{ field: "value", message: "Integer values must be invariant signed integers without separators or leading zeros." }];
    case "Decimal":
      return decimalPattern.test(value.trim())
        ? []
        : [{ field: "value", message: "Decimal values must use invariant digits and an optional fraction, without thousands separators or exponents." }];
    case "DateTime":
      return dateTimePattern.test(value.trim())
        ? []
        : [{ field: "value", message: "Date-time values must be ISO 8601 with an explicit offset or UTC marker." }];
    case "Json":
      return validateJson(value);
    case "SecretReference":
      return [{ field: "valueType", message: "Secret management is not available in this increment." }];
  }
}

function validateJson(value: string): FieldValidationError[] {
  try {
    const parsed = JSON.parse(value) as unknown;
    if (parsed === null || typeof parsed !== "object")
      return [{ field: "value", message: "JSON values must be an object or an array." }];
    if (value.includes('"$type"'))
      return [{ field: "value", message: "JSON values cannot contain a $type property." }];
    return [];
  } catch {
    return [{ field: "value", message: "JSON values must be valid JSON." }];
  }
}

function toApiValue(valueType: ValueType, value: string): unknown {
  switch (valueType) {
    case "String":
      return value;
    case "Boolean":
      return value === "true";
    case "Integer":
    case "Decimal":
    case "DateTime":
      return value.trim();
    case "Json":
      return JSON.parse(value) as unknown;
    case "SecretReference":
      throw new Error("Secret references cannot be written from DruChi Studio.");
  }
}

export function formValueFromRecord(value: unknown, valueType: ValueType): string {
  if (valueType === "SecretReference" || value === undefined || value === null)
    return "";
  if (typeof value === "string")
    return value;
  if (typeof value === "boolean")
    return value ? "true" : "false";
  return JSON.stringify(value, null, 2);
}
