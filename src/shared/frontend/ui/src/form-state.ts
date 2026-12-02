import { useCallback, useEffect, useRef, useState } from "react";
import type {
  FieldIssue,
  FieldPath,
  FieldState,
  FormState,
  ValidateField,
  ValidateForm,
  ValidationMode
} from "./form-types";

/**
 * Options for {@link useFormState}. `initialValues` are copied. Later changes
 * to the object passed by the caller do not change the form, and the form does
 * not write back into that object.
 */
export interface UseFormStateOptions<TValues extends Record<string, unknown>> {
  readonly initialValues: TValues;
  /** Defaults to `submit`. */
  readonly mode?: ValidationMode;
  readonly fields?: Readonly<Partial<Record<FieldPath, { readonly validate?: ValidateField<unknown> }>>>;
  /**
   * Form-level validator. It runs during submit and may return a list or a promise.
   * Field validators still run according to the validation mode.
   */
  readonly validate?: ValidateForm<TValues>;
  /**
   * Called with a copy of the values only after the current validation passes.
   * The callback may return a promise. A rejection is not stored as a field issue.
   */
  readonly onSubmit?: (values: TValues) => void | Promise<void>;
}

/** Bindings for one registered field. */
export interface FieldBinding {
  readonly name: FieldPath;
  readonly value: unknown;
  readonly onValueChange: (value: unknown) => void;
  readonly onBlur: () => void;
}

export interface UseFormStateResult<TValues extends Record<string, unknown>> extends FormState<TValues> {
  readonly getField: (path: FieldPath) => FieldState<unknown>;
  readonly setValue: (path: FieldPath, value: unknown) => void;
  /** Marks the field touched. Validates only when the mode is `blur`. */
  readonly blur: (path: FieldPath) => void;
  /** Marks the field touched without validating. */
  readonly touch: (path: FieldPath) => void;
  readonly register: (path: FieldPath, registration?: { readonly validate?: ValidateField<unknown> }) => FieldBinding;
  /** Drops a field so a late validation result cannot update it. */
  readonly unregister: (path: FieldPath) => void;
  readonly reset: () => void;
  /**
   * Validates the named fields and waits for asynchronous results.
   * It does not submit, does not run the form-level validator, and does not
   * change the submitting flag. Resolves `false` when a named field has issues
   * or a newer run supersedes the check.
   */
  readonly validateFields: (paths: readonly FieldPath[]) => Promise<boolean>;
  /**
   * Replaces the array at `path`. `previousIndexes[i]` is the source index of
   * the item now at `i`, or `-1` for a new item. Source indexes that are omitted
   * are removed. Issues and touched state move with an item. In-flight
   * validation for a removed or shifted path is aborted and cannot be reapplied.
   * A missing path is created. A non-array value is left unchanged.
   * Returns `false` when the path or the indexes are rejected.
   */
  readonly reviseArray: (path: FieldPath, next: readonly unknown[], previousIndexes: readonly number[]) => boolean;
  /**
   * Runs the current field and form validation, waiting for asynchronous
   * results. Calls `onSubmit` only when that current result has no issues.
   * Resolves `false` when validation blocks submission or a newer run
   * supersedes it. Rejects with the callback's error when `onSubmit` fails.
   */
  readonly submit: () => Promise<boolean>;
}

interface Store<TValues extends Record<string, unknown>> {
  values: TValues;
  initialValues: TValues;
  touched: Readonly<Record<string, true>>;
  fieldIssues: FormState<TValues>["issues"];
  formIssues: FormState<TValues>["issues"];
  pending: Readonly<Record<string, true>>;
  formPending: boolean;
  submitting: boolean;
  submitted: boolean;
}

interface ActiveRun {
  id: number;
  controller: AbortController;
  epoch: number;
  settled: boolean;
}

interface StartedRun {
  path: FieldPath;
  id: number;
  async: boolean;
  done: Promise<void>;
}

/**
 * Runtime form state.
 * Each validation run has an id. A result applies only when that id is still
 * the run for its field. `AbortSignal` tells a validator that it was superseded.
 * Ignoring the signal cannot make a stale result apply.
 */
export function useFormState<TValues extends Record<string, unknown>>(
  options: UseFormStateOptions<TValues>
): UseFormStateResult<TValues> {
  const [store, setStore] = useState<Store<TValues>>(() => initialStore(options.initialValues));
  const mirrorRef = useRef(store);
  const modeRef = useRef<ValidationMode>(options.mode ?? "submit");
  modeRef.current = options.mode ?? "submit";
  const fieldsRef = useRef(options.fields);
  fieldsRef.current = options.fields;
  const validateFormRef = useRef(options.validate);
  validateFormRef.current = options.validate;
  const onSubmitRef = useRef(options.onSubmit);
  onSubmitRef.current = options.onSubmit;
  const registrations = useRef(new Map<string, ValidateField<unknown> | undefined>());
  const removed = useRef(new Set<string>());
  const fieldRuns = useRef(new Map<string, ActiveRun>());
  const formRun = useRef<ActiveRun & { baselines: ReadonlyMap<string, number | undefined> } | undefined>(undefined);
  const runSerial = useRef(0);
  const epochRef = useRef(0);
  const submitGeneration = useRef(0);
  const mountedRef = useRef(true);

  const commit = (updater: (current: Store<TValues>) => Store<TValues>) => {
    const next = updater(mirrorRef.current);
    mirrorRef.current = next;
    setStore(next);
  };

  const validatorFor = (path: FieldPath): ValidateField<unknown> | undefined => {
    if (removed.current.has(path)) return undefined;
    const registered = registrations.current.get(path);
    if (registered) return registered;
    return fieldsRef.current?.[path]?.validate;
  };

  const pathsToValidate = (): string[] => {
    const paths = new Set<string>([
      ...Object.keys(fieldsRef.current ?? {}),
      ...registrations.current.keys()
    ]);
    for (const path of removed.current) paths.delete(path);
    return [...paths].sort();
  };

  const abortOutstanding = () => {
    for (const run of fieldRuns.current.values()) run.controller.abort();
    formRun.current?.controller.abort();
  };

  const currentEnough = (id: number, epoch: number, path?: FieldPath): boolean => {
    if (!mountedRef.current || epochRef.current !== epoch) return false;
    if (path !== undefined && removed.current.has(path)) return false;
    return true;
  };

  const startField = (path: FieldPath, values: TValues): StartedRun => {
    fieldRuns.current.get(path)?.controller.abort();
    const controller = new AbortController();
    const id = ++runSerial.current;
    const epoch = epochRef.current;
    const validate = validatorFor(path);
    if (!validate) {
      fieldRuns.current.set(path, { id, controller, epoch, settled: true });
      commit((current) => ({
        ...current,
        pending: omitFlag(current.pending, path),
        fieldIssues: replaceIssues(current.fieldIssues, path, [])
      }));
      return { path, id, async: false, done: Promise.resolve() };
    }
    const result = validate(readPath(values, path), { path, signal: controller.signal });
    if (!isThenable(result)) {
      const issues = normalizeIssues(path, result);
      fieldRuns.current.set(path, { id, controller, epoch, settled: true });
      commit((current) => ({
        ...current,
        pending: omitFlag(current.pending, path),
        fieldIssues: replaceIssues(current.fieldIssues, path, issues)
      }));
      return { path, id, async: false, done: Promise.resolve() };
    }
    fieldRuns.current.set(path, { id, controller, epoch, settled: false });
    commit((current) => ({ ...current, pending: { ...current.pending, [path]: true } }));
    const done = Promise.resolve(result).then(
      (value) => {
        applyField(path, id, epoch, normalizeIssues(path, value));
      },
      (error: unknown) => {
        applyField(path, id, epoch, [failureIssue(path, error)]);
      }
    );
    return { path, id, async: true, done };
  };

  const applyField = (path: FieldPath, id: number, epoch: number, issues: readonly FieldIssue[]) => {
    const run = fieldRuns.current.get(path);
    if (!currentEnough(id, epoch, path) || !run || run.id !== id) return;
    run.settled = true;
    commit((current) => ({
      ...current,
      pending: omitFlag(current.pending, path),
      fieldIssues: replaceIssues(current.fieldIssues, path, issues)
    }));
  };

  const startForm = (values: TValues): { id: number; async: boolean; done: Promise<void> } => {
    formRun.current?.controller.abort();
    const controller = new AbortController();
    const id = ++runSerial.current;
    const epoch = epochRef.current;
    const baselines = new Map<string, number | undefined>();
    for (const path of pathsToValidate()) baselines.set(path, fieldRuns.current.get(path)?.id);
    const validate = validateFormRef.current;
    formRun.current = { id, controller, epoch, settled: !validate, baselines };
    if (!validate) {
      commit((current) => (current.formPending ? { ...current, formPending: false } : current));
      return { id, async: false, done: Promise.resolve() };
    }
    const result = validate(values, { signal: controller.signal });
    if (!isThenable(result)) {
      applyForm(id, epoch, baselines, normalizeFormIssues(result));
      return { id, async: false, done: Promise.resolve() };
    }
    formRun.current = { id, controller, epoch, settled: false, baselines };
    commit((current) => ({ ...current, formPending: true }));
    const done = Promise.resolve(result).then(
      (value) => {
        applyForm(id, epoch, baselines, normalizeFormIssues(value));
      },
      (error: unknown) => {
        applyForm(id, epoch, baselines, [failureIssue("form", error)]);
      }
    );
    return { id, async: true, done };
  };

  const applyForm = (
    id: number,
    epoch: number,
    baselines: ReadonlyMap<string, number | undefined>,
    issues: readonly FieldIssue[]
  ) => {
    const run = formRun.current;
    if (!currentEnough(id, epoch) || !run || run.id !== id) return;
    run.settled = true;
    const grouped = groupIssues(issues);
    commit((current) => {
      const next: Record<string, readonly FieldIssue[]> = {};
      const paths = new Set<string>([...Object.keys(current.formIssues), ...grouped.keys()]);
      for (const path of paths) {
        const baseline = baselines.get(path);
        const currentId = fieldRuns.current.get(path)?.id;
        const newerField = baseline !== undefined && currentId !== baseline;
        if (newerField) {
          const existing = current.formIssues[path];
          if (existing) next[path] = existing;
          continue;
        }
        const list = grouped.get(path) ?? [];
        if (list.length > 0) next[path] = list;
      }
      return { ...current, formIssues: next, formPending: false };
    });
  };

  const invalidateField = (path: FieldPath) => {
    const existing = fieldRuns.current.get(path);
    if (!existing) return;
    existing.controller.abort();
    const id = ++runSerial.current;
    fieldRuns.current.set(path, {
      id,
      controller: new AbortController(),
      epoch: epochRef.current,
      settled: true
    });
    commit((current) => ({ ...current, pending: omitFlag(current.pending, path) }));
  };

  useEffect(() => {
    mountedRef.current = true;
    return () => {
      mountedRef.current = false;
      epochRef.current += 1;
      abortOutstanding();
    };
  }, []);

  const getField = useCallback((path: FieldPath): FieldState<unknown> => {
    const current = mirrorRef.current;
    const value = readPath(current.values, path);
    const initialValue = readPath(current.initialValues, path);
    return {
      value,
      initialValue,
      dirty: !sameValue(value, initialValue),
      touched: current.touched[path] === true,
      pending: current.pending[path] === true,
      issues: mergedPath(current, path)
    };
  }, []);

  const setValue = useCallback((path: FieldPath, value: unknown) => {
    let nextValues: TValues | undefined;
    let validate = false;
    commit((current) => {
      const values = writePath(current.values, path, value);
      if (values === undefined) return current;
      nextValues = values;
      validate = modeRef.current === "change" || mergedPath(current, path).length > 0;
      return { ...current, values };
    });
    if (nextValues === undefined) return;
    if (validate) startField(path, nextValues);
    else invalidateField(path);
  }, []);

  const blur = useCallback((path: FieldPath) => {
    commit((current) => {
      if (current.touched[path] === true) return current;
      return { ...current, touched: { ...current.touched, [path]: true } };
    });
    if (modeRef.current === "blur") startField(path, mirrorRef.current.values);
  }, []);

  const touch = useCallback((path: FieldPath) => {
    commit((current) => {
      if (current.touched[path] === true) return current;
      return { ...current, touched: { ...current.touched, [path]: true } };
    });
  }, []);

  const register = useCallback((path: FieldPath, registration?: { readonly validate?: ValidateField<unknown> }): FieldBinding => {
    removed.current.delete(path);
    if (registration && "validate" in registration) registrations.current.set(path, registration.validate);
    else if (!registrations.current.has(path)) registrations.current.set(path, undefined);
    return {
      name: path,
      value: readPath(mirrorRef.current.values, path),
      onValueChange: (value: unknown) => setValue(path, value),
      onBlur: () => blur(path)
    };
  }, [blur, setValue]);

  const unregister = useCallback((path: FieldPath) => {
    removed.current.add(path);
    registrations.current.delete(path);
    fieldRuns.current.get(path)?.controller.abort();
    fieldRuns.current.delete(path);
    commit((current) => ({
      ...current,
      pending: omitFlag(current.pending, path),
      fieldIssues: replaceIssues(current.fieldIssues, path, [])
    }));
  }, []);

  const validateFields = useCallback(async (paths: readonly FieldPath[]): Promise<boolean> => {
    const unique: string[] = [];
    for (const path of paths) {
      if (pathSegments(path) === undefined) return false;
      if (!unique.includes(path)) unique.push(path);
    }
    const started = unique.map((path) => startField(path, mirrorRef.current.values));
    if (started.some((field) => field.async)) await Promise.all(started.map((field) => field.done));
    if (!mountedRef.current) return false;
    if (started.some((field) => fieldRuns.current.get(field.path)?.id !== field.id)) return false;
    return unique.every((path) => mergedPath(mirrorRef.current, path).length === 0);
  }, []);

  const reviseArray = useCallback((path: FieldPath, next: readonly unknown[], previousIndexes: readonly number[]): boolean => {
    if (pathSegments(path) === undefined || next.length !== previousIndexes.length) return false;
    const currentValue = readPath(mirrorRef.current.values, path);
    if (currentValue !== undefined && !Array.isArray(currentValue)) return false;
    const source = Array.isArray(currentValue) ? currentValue : [];
    if (!revisionAccepted(source.length, previousIndexes)) return false;
    const destination = new Map<number, number>();
    const nextItems = previousIndexes.map((previous, position) => {
      if (previous >= 0) {
        destination.set(previous, position);
        return source[previous];
      }
      return cloneData(next[position]);
    });
    const drafted = writePath(mirrorRef.current.values, path, nextItems);
    if (drafted === undefined) return false;
    retargetRegistrations(registrations.current, removed.current, fieldsRef.current, path, destination);
    retargetRuns(fieldRuns.current, removed.current, path, destination);
    commit((current) => ({
      ...current,
      values: drafted,
      fieldIssues: remapIssues(current.fieldIssues, path, destination),
      formIssues: remapIssues(current.formIssues, path, destination),
      touched: remapFlags(current.touched, path, destination, "move"),
      pending: remapFlags(current.pending, path, destination, "unchanged")
    }));
    return true;
  }, []);

  const reset = useCallback(() => {
    epochRef.current += 1;
    submitGeneration.current += 1;
    abortOutstanding();
    fieldRuns.current.clear();
    formRun.current = undefined;
    commit((current) => ({
      values: cloneData(current.initialValues),
      initialValues: current.initialValues,
      touched: {},
      fieldIssues: {},
      formIssues: {},
      pending: {},
      formPending: false,
      submitting: false,
      submitted: false
    }));
  }, []);

  const submit = useCallback(async (): Promise<boolean> => {
    const generation = ++submitGeneration.current;
    const values = mirrorRef.current.values;
    const fields = pathsToValidate().map((path) => startField(path, values));
    const form = startForm(values);
    if (fields.some((field) => field.async) || form.async) {
      await Promise.all([form.done, ...fields.map((field) => field.done)]);
    }
    if (!mountedRef.current || submitGeneration.current !== generation) return false;
    if (fields.some((field) => fieldRuns.current.get(field.path)?.id !== field.id)) return false;
    if (formRun.current?.id !== form.id) return false;
    const issues = mergeIssues(mirrorRef.current.fieldIssues, mirrorRef.current.formIssues);
    if (hasIssues(issues)) {
      commit((current) => ({ ...current, submitting: false, submitted: false }));
      return false;
    }
    commit((current) => ({ ...current, submitting: true, submitted: false }));
    try {
      const outcome = onSubmitRef.current?.(cloneData(values));
      if (isThenable(outcome)) await outcome;
      if (!mountedRef.current || submitGeneration.current !== generation) return false;
      commit((current) => ({ ...current, submitting: false, submitted: true }));
      return true;
    } catch (error) {
      if (mountedRef.current && submitGeneration.current === generation) {
        commit((current) => ({ ...current, submitting: false, submitted: false }));
      }
      throw error;
    }
  }, []);

  const issues = mergeIssues(store.fieldIssues, store.formIssues);
  return {
    values: store.values,
    dirty: !sameValue(store.values, store.initialValues),
    submitting: store.submitting,
    submitted: store.submitted,
    validating: store.formPending || Object.keys(store.pending).length > 0,
    issues,
    getField,
    setValue,
    blur,
    touch,
    register,
    unregister,
    reset,
    validateFields,
    reviseArray,
    submit
  };
}

function initialStore<TValues extends Record<string, unknown>>(initialValues: TValues): Store<TValues> {
  const copied = cloneData(initialValues);
  return {
    values: cloneData(copied),
    initialValues: copied,
    touched: {},
    fieldIssues: {},
    formIssues: {},
    pending: {},
    formPending: false,
    submitting: false,
    submitted: false
  };
}

function mergedPath<TValues extends Record<string, unknown>>(store: Store<TValues>, path: FieldPath): readonly FieldIssue[] {
  return dedupe([...(store.fieldIssues[path] ?? []), ...(store.formIssues[path] ?? [])]);
}

function mergeIssues(
  fieldIssues: Store<Record<string, unknown>>["fieldIssues"],
  formIssues: Store<Record<string, unknown>>["formIssues"]
): Store<Record<string, unknown>>["fieldIssues"] {
  const merged: Record<string, readonly FieldIssue[]> = {};
  for (const path of new Set([...Object.keys(fieldIssues), ...Object.keys(formIssues)])) {
    const list = dedupe([...(fieldIssues[path] ?? []), ...(formIssues[path] ?? [])]);
    if (list.length > 0) merged[path] = list;
  }
  return merged;
}

function hasIssues(issues: Store<Record<string, unknown>>["fieldIssues"]): boolean {
  return Object.values(issues).some((list) => (list?.length ?? 0) > 0);
}

function dedupe(issues: readonly FieldIssue[]): FieldIssue[] {
  const seen = new Set<string>();
  const next: FieldIssue[] = [];
  for (const issue of issues) {
    const key = `${issue.path}\0${issue.code}\0${issue.message}`;
    if (seen.has(key)) continue;
    seen.add(key);
    next.push(issue);
  }
  return next;
}

function groupIssues(issues: readonly FieldIssue[]): Map<string, readonly FieldIssue[]> {
  const grouped = new Map<string, FieldIssue[]>();
  for (const issue of issues) {
    const current = grouped.get(issue.path);
    if (current) current.push(issue);
    else grouped.set(issue.path, [issue]);
  }
  return grouped;
}

function normalizeIssues(path: FieldPath, result: unknown): readonly FieldIssue[] {
  if (!Array.isArray(result)) {
    return [{ path, code: "invalid-result", message: "Validation must return a list of issues." }];
  }
  return result.slice();
}

function normalizeFormIssues(result: unknown): readonly FieldIssue[] {
  if (!Array.isArray(result)) {
    return [{ path: "form", code: "invalid-result", message: "Validation must return a list of issues." }];
  }
  return result.slice();
}

function failureIssue(path: FieldPath, error: unknown): FieldIssue {
  const message = error instanceof Error && error.message.length > 0 ? error.message : "Validation failed.";
  return { path, code: "validation-failed", message };
}

function replaceIssues(
  issues: Store<Record<string, unknown>>["fieldIssues"],
  path: FieldPath,
  next: readonly FieldIssue[]
): Store<Record<string, unknown>>["fieldIssues"] {
  if (next.length === 0) {
    if (issues[path] === undefined) return issues;
    const copy = { ...issues };
    delete copy[path];
    return copy;
  }
  return { ...issues, [path]: next };
}

function omitFlag(flags: Readonly<Record<string, true>>, path: string): Readonly<Record<string, true>> {
  if (flags[path] !== true) return flags;
  const copy = { ...flags };
  delete copy[path];
  return copy;
}

function isThenable(value: unknown): value is Promise<unknown> {
  return (typeof value === "object" || typeof value === "function") && value !== null && typeof (value as { then?: unknown }).then === "function";
}

function isPlainObject(value: unknown): value is Record<string, unknown> {
  if (value === null || typeof value !== "object" || Array.isArray(value)) return false;
  const prototype = Object.getPrototypeOf(value);
  return prototype === Object.prototype || prototype === null;
}

function cloneData<T>(value: T): T {
  if (Array.isArray(value)) return value.map((item) => cloneData(item)) as T;
  if (isPlainObject(value)) {
    const copy: Record<string, unknown> = {};
    for (const key of Object.keys(value)) copy[key] = cloneData(value[key]);
    return copy as T;
  }
  return value;
}

function sameValue(left: unknown, right: unknown): boolean {
  if (Object.is(left, right)) return true;
  if (Array.isArray(left) || Array.isArray(right)) {
    if (!Array.isArray(left) || !Array.isArray(right) || left.length !== right.length) return false;
    return left.every((item, index) => sameValue(item, right[index]));
  }
  if (isPlainObject(left) && isPlainObject(right)) {
    const leftKeys = Object.keys(left);
    const rightKeys = Object.keys(right);
    if (leftKeys.length !== rightKeys.length) return false;
    return leftKeys.every((key) => sameValue(left[key], right[key]));
  }
  return false;
}

function pathSegments(path: FieldPath): string[] | undefined {
  if (path.length === 0) return undefined;
  const segments = path.split(".");
  if (segments.some((segment) => segment.length === 0)) return undefined;
  return segments;
}

function isIndex(segment: string): boolean {
  return /^[0-9]+$/.test(segment);
}

function readPath(source: unknown, path: FieldPath): unknown {
  const segments = pathSegments(path);
  if (segments === undefined) return undefined;
  let current = source;
  for (const segment of segments) {
    if (Array.isArray(current)) {
      if (!isIndex(segment)) return undefined;
      current = current[Number(segment)];
      continue;
    }
    if (!isPlainObject(current)) return undefined;
    current = current[segment];
  }
  return current;
}

const rejected = Symbol("rejected");

function writePath<T>(source: T, path: FieldPath, next: unknown): T | undefined {
  const segments = pathSegments(path);
  if (segments === undefined) return undefined;
  const updated = writeSegment(source, segments, 0, next);
  if (updated === rejected) return undefined;
  return updated as T;
}

function writeSegment(current: unknown, segments: readonly string[], index: number, next: unknown): unknown {
  const segment = segments[index] ?? "";
  const last = index === segments.length - 1;
  const numeric = isIndex(segment);
  if (last) {
    if (numeric) {
      if (current !== undefined && !Array.isArray(current)) return rejected;
      const copy = Array.isArray(current) ? current.slice() : [];
      copy[Number(segment)] = next;
      return copy;
    }
    if (current !== undefined && !isPlainObject(current)) return rejected;
    const copy = isPlainObject(current) ? { ...current } : {};
    copy[segment] = next;
    return copy;
  }
  if (numeric) {
    if (current !== undefined && !Array.isArray(current)) return rejected;
    const copy = Array.isArray(current) ? current.slice() : [];
    const child = writeSegment(copy[Number(segment)], segments, index + 1, next);
    if (child === rejected) return rejected;
    copy[Number(segment)] = child;
    return copy;
  }
  if (current !== undefined && !isPlainObject(current)) return rejected;
  const copy = isPlainObject(current) ? { ...current } : {};
  const child = writeSegment(copy[segment], segments, index + 1, next);
  if (child === rejected) return rejected;
  copy[segment] = child;
  return copy;
}

function revisionAccepted(length: number, previousIndexes: readonly number[]): boolean {
  const seen = new Set<number>();
  for (const index of previousIndexes) {
    if (!Number.isInteger(index) || index < -1 || index >= length) return false;
    if (index === -1) continue;
    if (seen.has(index)) return false;
    seen.add(index);
  }
  return true;
}

/** `undefined` when the path is outside the array. `null` when its item was removed. */
function retargetPath(path: string, base: string, destination: ReadonlyMap<number, number>): string | null | undefined {
  const marker = `${base}.`;
  if (!path.startsWith(marker)) return undefined;
  const rest = path.slice(marker.length);
  const dot = rest.indexOf(".");
  const segment = dot === -1 ? rest : rest.slice(0, dot);
  if (!isIndex(segment)) return undefined;
  const nextIndex = destination.get(Number(segment));
  if (nextIndex === undefined) return null;
  if (nextIndex === Number(segment)) return path;
  const suffix = dot === -1 ? "" : rest.slice(dot);
  return `${base}.${nextIndex}${suffix}`;
}

function remapIssues(
  issues: Store<Record<string, unknown>>["fieldIssues"],
  base: string,
  destination: ReadonlyMap<number, number>
): Store<Record<string, unknown>>["fieldIssues"] {
  const next: Record<string, readonly FieldIssue[]> = {};
  const moved: { target: string; value: readonly FieldIssue[] }[] = [];
  for (const key of Object.keys(issues)) {
    const value = issues[key];
    if (value === undefined) continue;
    const target = retargetPath(key, base, destination);
    if (target === undefined || target === key) {
      next[key] = value;
      continue;
    }
    if (target === null) continue;
    moved.push({
      target,
      value: value.map((issue) => (issue.path === key ? { ...issue, path: target } : issue))
    });
  }
  for (const change of moved) next[change.target] = change.value;
  return next;
}

function remapFlags(
  flags: Readonly<Record<string, true>>,
  base: string,
  destination: ReadonlyMap<number, number>,
  mode: "move" | "unchanged"
): Readonly<Record<string, true>> {
  const next: Record<string, true> = {};
  const moved: { target: string }[] = [];
  for (const key of Object.keys(flags)) {
    if (flags[key] !== true) continue;
    const target = retargetPath(key, base, destination);
    if (target === undefined || target === key) {
      next[key] = true;
      continue;
    }
    if (target === null || mode === "unchanged") continue;
    moved.push({ target });
  }
  for (const change of moved) next[change.target] = true;
  return next;
}

function retargetRegistrations(
  registrations: Map<string, ValidateField<unknown> | undefined>,
  removed: Set<string>,
  fields: UseFormStateOptions<Record<string, unknown>>["fields"],
  base: string,
  destination: ReadonlyMap<number, number>
) {
  const changes: { from: string; target: string | null; validate: ValidateField<unknown> | undefined }[] = [];
  for (const [key, registered] of registrations.entries()) {
    const target = retargetPath(key, base, destination);
    if (target === undefined || target === key) continue;
    changes.push({ from: key, target, validate: registered ?? fields?.[key]?.validate });
  }
  const known = new Set(changes.map((change) => change.from));
  for (const key of Object.keys(fields ?? {})) {
    if (known.has(key)) continue;
    const target = retargetPath(key, base, destination);
    if (target === undefined || target === key) continue;
    changes.push({ from: key, target, validate: fields?.[key]?.validate });
  }
  for (const change of changes) {
    if (registrations.has(change.from)) registrations.delete(change.from);
    removed.add(change.from);
  }
  for (const change of changes) {
    if (change.target === null) continue;
    registrations.set(change.target, change.validate);
    removed.delete(change.target);
  }
}

function retargetRuns(
  runs: Map<string, ActiveRun>,
  removed: Set<string>,
  base: string,
  destination: ReadonlyMap<number, number>
) {
  const changed: string[] = [];
  for (const key of runs.keys()) {
    const target = retargetPath(key, base, destination);
    if (target === undefined || target === key) continue;
    changed.push(key);
  }
  for (const key of changed) {
    runs.get(key)?.controller.abort();
    runs.delete(key);
    removed.add(key);
  }
}
