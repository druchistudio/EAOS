import React, { useId, type AriaAttributes, type ReactNode } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  choiceControlClass,
  composeClassNames,
  controlRingStyle,
  formSectionTitleTextStyle,
  labelTextStyle,
  isMarkedInvalid,
  joinIds,
  textFromBinding
} from "./form-control";

/** One option in a `RadioGroup`. This is data, not a second radio component. */
export interface RadioOption {
  value: string;
  label: ReactNode;
  disabled?: boolean;
  describedBy?: string;
}

/**
 * Native radio group. Options share one name, so the browser handles arrow keys.
 * The selected value is the option's string. There is no separate `Radio` export.
 */
export interface RadioGroupProps {
  id?: string;
  name?: string;
  label: ReactNode;
  options: readonly RadioOption[];
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. Non-strings select nothing. */
  binding?: FieldBinding;
  disabled?: boolean;
  required?: boolean;
  invalid?: boolean;
  describedBy?: string;
  /** Merged with `describedBy`. A caller value is kept. */
  "aria-describedby"?: string;
  /** Kept when `invalid` is not true. */
  "aria-invalid"?: AriaAttributes["aria-invalid"];
  pending?: boolean;
  className?: string;
}

export function RadioGroup({
  id,
  name,
  label,
  options,
  value,
  onValueChange,
  binding,
  disabled = false,
  required = false,
  invalid,
  describedBy,
  "aria-describedby": suppliedDescribedBy,
  "aria-invalid": suppliedInvalid,
  pending = false,
  className
}: RadioGroupProps) {
  const generatedName = useId();
  const groupName = name ?? binding?.name ?? generatedName;
  const selected = textFromBinding(binding, value);
  const described = joinIds(describedBy, suppliedDescribedBy);
  const marked = isMarkedInvalid(invalid, suppliedInvalid);
  return (
    <fieldset
      id={id}
      disabled={disabled}
      data-invalid={marked ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={described}
      aria-busy={pending ? true : undefined}
      className={composeClassNames("m-0 min-w-0 max-w-full border-0 p-0", className)}
    >
      <legend data-typography-role="form-section-title" style={formSectionTitleTextStyle}>{label}</legend>
      <div className="tw:grid tw:gap-2">
        {options.map((option) => {
          const optionId = `${groupName}-${option.value}`;
          return (
            <label key={option.value} htmlFor={optionId} className="tw:inline-flex tw:items-center tw:gap-2" data-typography-role="form-label" style={labelTextStyle}>
              <input
                id={optionId}
                type="radio"
                name={groupName}
                value={option.value}
                checked={selected === option.value}
                required={required}
                disabled={disabled || option.disabled === true}
                data-invalid={marked ? "true" : undefined}
                aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
                aria-describedby={joinIds(described, option.describedBy)}
                className={choiceControlClass}
                style={controlRingStyle}
                onChange={() => {
                  onValueChange?.(option.value);
                  binding?.onValueChange(option.value);
                }}
                onBlur={() => {
                  binding?.onBlur();
                }}
              />
              <span>{option.label}</span>
            </label>
          );
        })}
      </div>
    </fieldset>
  );
}
