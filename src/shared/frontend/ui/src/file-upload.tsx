import React, { useId, useRef, type InputHTMLAttributes } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  composeClassNames,
  buttonTextStyle,
  controlRingStyle,
  controlSurfaceStyle,
  helperTextStyle,
  inputTextStyle,
  isMarkedInvalid,
  joinIds,
  textControlClass
} from "./form-control";

/**
 * Selected files for {@link FileUpload}.
 * A single control uses `File` or `null`. A multiple control uses a `File` array.
 * The native input is not given a file name as its value.
 */
export type FileUploadValue = File | null | readonly File[];

interface FileUploadShared extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "onChange" | "multiple"> {
  /** Snapshot from `useFormState().register`. An explicit `value` wins. Incompatible values stay unchanged and display as empty. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  /** Mirrors `FieldState.pending`. This control does not validate or upload. */
  pending?: boolean;
}

/** One file. `null` means the selection is empty. */
export interface FileUploadSingleProps extends FileUploadShared {
  multiple?: false;
  value?: File | null;
  onValueChange?: (value: File | null) => void;
}

/** A file list. An empty array means nothing is selected. A new selection replaces the list. */
export interface FileUploadMultipleProps extends FileUploadShared {
  multiple: true;
  value?: readonly File[];
  onValueChange?: (value: readonly File[]) => void;
}

/**
 * Client-side file selection. `accept` is only a browser picker hint.
 * The control does not read file contents, create object URLs, or upload.
 * The native input value is cleared after a change, so `required` is exposed with
 * `aria-required` and enforced by the form validator. The native constraint is not
 * used, because it would reject a selected file whose input value has been cleared.
 * Server-side file validation belongs to the consuming application.
 */
export type FileUploadProps = FileUploadSingleProps | FileUploadMultipleProps;

function isFile(value: unknown): value is File {
  return typeof File !== "undefined" && value instanceof File;
}

function isFileArray(value: unknown): value is readonly File[] {
  return Array.isArray(value) && value.every(isFile);
}

function selectedFiles(multiple: boolean, value: unknown, binding: FieldBinding | undefined): readonly File[] {
  if (value !== undefined) {
    if (multiple) return isFileArray(value) ? value : [];
    if (value === null) return [];
    return isFile(value) ? [value] : [];
  }
  const bound = binding?.value;
  if (multiple) return isFileArray(bound) ? bound : [];
  return isFile(bound) ? [bound] : [];
}

function publishSelection(
  multiple: boolean,
  onValueChange: FileUploadProps["onValueChange"],
  binding: FieldBinding | undefined,
  next: readonly File[]
) {
  if (multiple) {
    const files = next.slice();
    (onValueChange as ((value: readonly File[]) => void) | undefined)?.(files);
    binding?.onValueChange(files);
    return;
  }
  const file = next[0] ?? null;
  (onValueChange as ((value: File | null) => void) | undefined)?.(file);
  binding?.onValueChange(file);
}

function resetNativeValue(input: HTMLInputElement | null) {
  if (input !== null) input.value = "";
}

const actionClass =
  "inline-flex min-h-8 items-center rounded-md border border-input bg-background px-3 text-inherit outline-none focus-visible:ring-2 focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50";

export function FileUpload({
  multiple = false,
  value,
  onValueChange,
  binding,
  invalid,
  describedBy,
  pending = false,
  className,
  style,
  name,
  id,
  disabled = false,
  required = false,
  onBlur,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy,
  "aria-required": suppliedRequired,
  ...props
}: FileUploadProps) {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const statusId = `${inputId}-selection`;
  const inputRef = useRef<HTMLInputElement>(null);
  const files = selectedFiles(multiple, value, binding);
  const marked = isMarkedInvalid(invalid, suppliedInvalid);
  const publish = (next: readonly File[]) => publishSelection(multiple, onValueChange, binding, next);
  const reset = () => resetNativeValue(inputRef.current);
  return (
    <div
      data-invalid={marked ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      className={composeClassNames("tw:grid min-w-0 max-w-full tw:gap-2", className)}
    >
      <input
        {...props}
        ref={inputRef}
        id={inputId}
        type="file"
        multiple={multiple}
        name={name ?? binding?.name}
        disabled={disabled}
        aria-required={required ? true : suppliedRequired}
        data-invalid={marked ? "true" : undefined}
        data-pending={pending ? "true" : undefined}
        aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
        aria-describedby={joinIds(describedBy, suppliedDescribedBy, statusId)}
        aria-busy={pending ? true : suppliedBusy}
        className={textControlClass}
        style={{ ...inputTextStyle, ...controlSurfaceStyle, ...controlRingStyle, ...style }}
        onChange={(event) => {
          const chosen = Array.from(event.currentTarget.files ?? []);
          resetNativeValue(event.currentTarget);
          publish(chosen);
        }}
        onBlur={(event) => {
          onBlur?.(event);
          binding?.onBlur();
        }}
      />
      <div id={statusId} data-typography-role="form-helper" aria-live="polite" aria-atomic="true" className="tw:grid tw:gap-2" style={helperTextStyle}>
        {files.length === 0 ? <p data-typography-role="body-small" className="tw:m-0">{multiple ? "No files selected" : "No file selected"}</p> : null}
        {files.length > 0 ? (
          <ul className="tw:m-0 tw:grid tw:list-disc tw:gap-2 tw:pl-5">
            {files.map((file, index) => (
              <li key={`${file.name}:${file.size}:${file.lastModified}:${index}`} className="tw:grid tw:gap-1">
                <span data-typography-role="body-small">{file.name}</span>
                {multiple ? (
                  <button
                    type="button"
                    className={actionClass}
                    style={{ ...buttonTextStyle, ...controlRingStyle }}
                    disabled={disabled}
                    onClick={() => {
                      publish(files.filter((_, item) => item !== index));
                      reset();
                      inputRef.current?.focus();
                    }}
                  >
                    Remove {file.name}
                  </button>
                ) : null}
              </li>
            ))}
          </ul>
        ) : null}
        {files.length > 0 ? (
          <button
            type="button"
            className={actionClass}
            style={{ ...buttonTextStyle, ...controlRingStyle }}
            disabled={disabled}
            onClick={() => {
              publish([]);
              reset();
              inputRef.current?.focus();
            }}
          >
            Clear selection
          </button>
        ) : null}
      </div>
    </div>
  );
}
