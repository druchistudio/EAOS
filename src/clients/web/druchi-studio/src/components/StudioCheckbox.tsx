import { useId } from "react";
import { Checkbox, Label } from "@eaos/ui";

export function StudioCheckbox({ label, checked, onChange, disabled = false }: {
  label: string;
  checked: boolean;
  onChange: (checked: boolean) => void;
  disabled?: boolean;
}) {
  const id = useId();
  return <Label className="check-row" htmlFor={id} style={{ gap: 8, flexWrap: "nowrap" }}>
    <Checkbox id={id} value={checked} disabled={disabled} onValueChange={onChange} />
    <span>{label}</span>
  </Label>;
}
