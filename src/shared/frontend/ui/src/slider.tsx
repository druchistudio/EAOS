import React, { useId } from "react";

/**
 * Native range slider. The value stays on the existing typography scale
 * when Settings uses it; this control does not define a second scale.
 */
export interface SliderProps {
  id?: string;
  label: string;
  value: number;
  min: number;
  max: number;
  step: number;
  onValueChange: (value: number) => void;
}

export function Slider({ id, label, value, min, max, step, onValueChange }: SliderProps) {
  const generated = useId();
  const inputId = id ?? generated;
  const shown = Number.isFinite(value) ? value.toFixed(1) : "";
  return (
    <div className="eaos-slider" style={{ display: "flex", flexDirection: "column", gap: 4, width: "100%", minWidth: 0 }}>
      <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 8 }}>
        <label htmlFor={inputId} data-typography-role="form-label">{label}</label>
        <output htmlFor={inputId}>{shown}</output>
      </div>
      <input
        id={inputId}
        type="range"
        min={min}
        max={max}
        step={step}
        value={value}
        aria-valuemin={min}
        aria-valuemax={max}
        aria-valuenow={value}
        aria-valuetext={shown}
        style={{ width: "100%", margin: 0 }}
        onChange={(event) => onValueChange(Number(event.currentTarget.value))}
      />
    </div>
  );
}
