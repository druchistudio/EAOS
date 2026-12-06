import React, { type CSSProperties, HTMLAttributes, ReactNode } from "react";
import { TreatmentStyles, treatmentStyle, useRenderedTreatment } from "./host";
import type { ComponentKind, TreatmentDefinition, TreatmentMode, TreatmentViewport } from "./types";

type Native = "div" | "button" | "section";

export function Surface({
  treatment,
  component = "surface",
  mode = "light",
  viewport = "regular",
  pageColor,
  native = "div",
  className,
  children,
  selected = false,
  style,
  ...rest
}: {
  treatment: TreatmentDefinition;
  component?: ComponentKind;
  mode?: TreatmentMode;
  viewport?: TreatmentViewport;
  pageColor?: string;
  native?: Native;
  className?: string;
  children?: ReactNode;
  selected?: boolean;
  style?: CSSProperties;
} & Omit<HTMLAttributes<HTMLElement>, "style" | "className">) {
  const rendered = useRenderedTreatment(treatment, component, mode, viewport, pageColor);
  const shared = {
    ...rest,
    className,
    "data-vt": rendered?.scope,
    "data-preset": treatment.presetId ?? undefined,
    style: { ...(rendered ? treatmentStyle(rendered.variables) : {}), ...style }
  };
  return (
    <>
      <TreatmentStyles />
      {native === "button" ? (
        <button {...shared} type="button" aria-pressed={selected}>
          <span className="vt-content">{children}</span>
        </button>
      ) : native === "section" ? (
        <section {...shared}>
          <span className="vt-content">{children}</span>
        </section>
      ) : (
        <div {...shared}>
          <span className="vt-content">{children}</span>
        </div>
      )}
    </>
  );
}
