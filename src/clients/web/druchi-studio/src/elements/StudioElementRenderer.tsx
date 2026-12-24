import { Button, type DruChiElementVariant } from "@eaos/ui";

export interface StudioElementManifestNode {
  instanceId: string;
  exportId: string;
  properties: Record<string, unknown>;
}

const variants = new Set<DruChiElementVariant>([
  "default", "secondary", "outline", "ghost", "success", "danger", "info"
]);
const sizes = new Set(["sm", "md", "lg"]);
const buttonTypes = new Set(["button", "submit", "reset"]);

/**
 * Static, source-controlled adapter for immutable Studio Element manifests.
 * Catalogue data selects an allowlisted adapter; it never supplies a module path,
 * component name to import, event handler, HTML, or executable expression.
 */
export function StudioElementRenderer({ element }: { element: StudioElementManifestNode }) {
  switch (element.exportId) {
    case "eaos.ui.Button":
      return <StudioButtonAdapter properties={element.properties} />;
    default:
      return (
        <div role="alert" data-studio-element-error="unsupported-export">
          This published page contains an Element that is not supported by this Studio runtime.
        </div>
      );
  }
}

function StudioButtonAdapter({ properties }: { properties: Record<string, unknown> }) {
  const content = typeof properties.content === "string" ? properties.content : "";
  const variant = typeof properties.variant === "string" && variants.has(properties.variant as DruChiElementVariant)
    ? properties.variant as DruChiElementVariant
    : "default";
  const size = typeof properties.size === "string" && sizes.has(properties.size)
    ? properties.size as "sm" | "md" | "lg"
    : "md";
  const type = typeof properties.type === "string" && buttonTypes.has(properties.type)
    ? properties.type as "button" | "submit" | "reset"
    : "button";
  const disabled = properties.disabled === true;

  return (
    <Button variant={variant} size={size} type={type} disabled={disabled}>
      {content}
    </Button>
  );
}
