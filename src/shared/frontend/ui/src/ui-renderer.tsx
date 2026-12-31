import * as React from "react";
import { getElementAdapter } from "./element-adapters";

export interface UIElementManifestNode {
  readonly instanceId: string;
  readonly exportId: string;
  readonly properties: Readonly<Record<string, unknown>>;
}

/**
 * Canonical, source-controlled renderer for governed UI Element manifests.
 * Manifests select an exact allowlisted export; they cannot supply executable
 * code, module paths, HTML, or event handlers.
 */
export function UIRenderer({ element }: { readonly element: UIElementManifestNode }) {
  const adapter = getElementAdapter(element.exportId);
  if (!adapter) {
    return (
      <div role="alert" data-ui-renderer-error="unsupported-export">
        This published content contains a UI Element that is not supported by this runtime.
      </div>
    );
  }

  return <>{adapter.renderPreview(element.properties)}</>;
}
