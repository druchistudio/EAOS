/**
 * Public form and field contracts for DruChi Elements.
 * These types are independent of any validation or form-state library.
 */

/**
 * Dotted path identifying a field.
 * Segments are property names or array indexes, such as `email`,
 * `address.city`, and `items.0.name`.
 */
export type FieldPath = string;

/**
 * One engine-independent validation issue.
 * A field may have more than one issue.
 */
export interface FieldIssue {
  readonly path: FieldPath;
  /** Stable machine-readable identifier. */
  readonly code: string;
  /** User-facing text used for accessible error presentation. */
  readonly message: string;
}

/**
 * State of one field. `value` is the current value and `initialValue` is the
 * value restored by reset. `TValue` is preserved as supplied by the caller.
 */
export interface FieldState<TValue> {
  readonly value: TValue;
  readonly initialValue: TValue;
  readonly dirty: boolean;
  readonly touched: boolean;
  readonly pending: boolean;
  readonly issues: readonly FieldIssue[];
}

/**
 * State of a form. `issues` is addressable by field path, and each path may
 * carry multiple issues. `TValues` preserves the caller's value types.
 */
export interface FormState<TValues extends Record<string, unknown> = Record<string, unknown>> {
  readonly values: TValues;
  readonly dirty: boolean;
  readonly submitting: boolean;
  readonly submitted: boolean;
  readonly validating: boolean;
  readonly issues: Readonly<Partial<Record<FieldPath, readonly FieldIssue[]>>>;
}

/** When DruChi Elements runs validation. */
export type ValidationMode = "change" | "blur" | "submit";

/** Synchronous validation issues. An empty list means the value is valid. */
export type ValidationResult = readonly FieldIssue[];

/** Asynchronous validation issues. An empty list means the value is valid. */
export type AsyncValidationResult = Promise<ValidationResult>;

/** A validation result, either already available or still running. */
export type FieldValidationResult = ValidationResult | AsyncValidationResult;

/** Context passed to a validation function. `signal` aborts a superseded run. */
export interface ValidationContext {
  readonly path: FieldPath;
  readonly signal?: AbortSignal;
}

/**
 * Validates one field value. The same function may return a list or a promise.
 * `TValue` is the field value and is not coerced by this contract.
 */
export type ValidateField<TValue> = (
  value: TValue,
  context: ValidationContext
) => FieldValidationResult;

/**
 * Field validator that returns its issues immediately.
 * A function typed as `ValidateField` is not accepted here, because that type
 * may return a promise. Asynchronous validation uses `ValidateField`.
 */
export type SyncValidateField<TValue> = (
  value: TValue,
  context: ValidationContext
) => ValidationResult;

/**
 * Validates a whole form. Issues identify their fields by `path`.
 * The runtime runs this during submit. It may return a list or a promise.
 */
export type ValidateForm<TValues> = (
  values: TValues,
  context: { readonly signal?: AbortSignal }
) => FieldValidationResult;

/**
 * Issues supplied by the application, including issues mapped from a server
 * response. The application performs that mapping. This package does not
 * depend on an API client.
 */
export type ServerFieldIssues = readonly FieldIssue[];
