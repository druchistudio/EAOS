import React, { useMemo, type CSSProperties } from "react";
import { renderTreatment, TREATMENT_ENGINE_CSS, type RenderedTreatment } from "./render";
import type { ComponentKind, TreatmentDefinition, TreatmentMode, TreatmentViewport } from "./types";

export function useRenderedTreatment(
  treatment: TreatmentDefinition | null | undefined,
  component: ComponentKind,
  mode: TreatmentMode = "light",
  viewport: TreatmentViewport = "regular",
  pageColor?: string
): RenderedTreatment | null {
  return useMemo(() => {
    if (!treatment) return null;
    const rendered = renderTreatment({ definition: treatment, component, mode, viewport, pageColor });
    return rendered.errors.length > 0 ? null : rendered;
  }, [treatment, component, mode, viewport, pageColor]);
}

export function TreatmentStyles() {
  return <style data-vt-engine="">{TREATMENT_ENGINE_CSS}</style>;
}

export function treatmentStyle(variables: Readonly<Record<string, string>>): CSSProperties {
  return variables as CSSProperties;
}
