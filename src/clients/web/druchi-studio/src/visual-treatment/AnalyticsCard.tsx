import { Surface } from "@eaos/ui/treatment";
import type { TreatmentDefinition, TreatmentMode, TreatmentViewport } from "@eaos/ui/treatment";
import { SAMPLE_REVENUE } from "./money";

export function AnalyticsCard({
  label,
  treatment,
  mode,
  viewport,
  pageColor,
  selected,
  onSelect
}: {
  label: string;
  treatment: TreatmentDefinition;
  mode: TreatmentMode;
  viewport: TreatmentViewport;
  pageColor: string;
  selected: boolean;
  onSelect: () => void;
}) {
  return (
    <figure className="vt-figure">
      <Surface
        native="button"
        component="card"
        treatment={treatment}
        mode={mode}
        viewport={viewport}
        pageColor={pageColor}
        selected={selected}
        className={selected ? "vt-card vt-selected" : "vt-card"}
        aria-label={`${label}. Net revenue ${SAMPLE_REVENUE}`}
        onClick={onSelect}
      >
        <span>Net revenue</span>
        <strong>{SAMPLE_REVENUE}</strong>
        <span>+8.4% vs last month</span>
        <span>West region · April</span>
      </Surface>
      <figcaption>{label}</figcaption>
    </figure>
  );
}
