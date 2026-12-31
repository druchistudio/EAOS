import * as React from "react";
import type { ReactNode } from "react";
import { Button, type ButtonProps } from "./button";

/**
 * Source-controlled adapters available to governed platform Element preview/runtime.
 * A component export is not eligible merely because it exists in @eaos/ui:
 * it must be explicitly registered here and have a matching server contract.
 */
export interface ElementAdapterDefinition {
  readonly exportId: string;
  readonly packageName: "@eaos/ui";
  readonly componentName: string;
  readonly displayName: string;
  readonly category: string;
  readonly description: string;
  readonly runtimeMin: string;
  readonly runtimeMaxMajor: number;
  readonly supportedProperties: readonly string[];
  renderPreview(properties?: Readonly<Record<string, unknown>>): ReactNode;
}

const buttonVariants = ["default", "secondary", "outline", "ghost", "success", "danger", "info"] as const;
const buttonSizes = ["sm", "md", "lg"] as const;
const buttonTypes = ["button", "submit", "reset"] as const;

function buttonPreview(properties: Readonly<Record<string, unknown>> = {}): ReactNode {
  const variant = buttonVariants.includes(properties.variant as (typeof buttonVariants)[number])
    ? properties.variant as ButtonProps["variant"] : "default";
  const size = buttonSizes.includes(properties.size as (typeof buttonSizes)[number])
    ? properties.size as ButtonProps["size"] : "md";
  const type = buttonTypes.includes(properties.type as (typeof buttonTypes)[number])
    ? properties.type as ButtonProps["type"] : "button";
  const content = typeof properties.content === "string" && properties.content.length > 0
    ? properties.content : "Preview action";
  return <Button type={type} variant={variant} size={size} disabled={properties.disabled === true}>{content}</Button>;
}

const adapters = {
  "eaos.ui.Button": {
    exportId: "eaos.ui.Button",
    packageName: "@eaos/ui",
    componentName: "Button",
    displayName: "Button",
    category: "Actions",
    description: "Triggers an approved user action.",
    runtimeMin: "1.0.0",
    runtimeMaxMajor: 1,
    supportedProperties: ["content", "variant", "size", "disabled", "type"],
    renderPreview: buttonPreview
  }
} satisfies Record<string, ElementAdapterDefinition>;

/** Exact, case-sensitive adapter lookup. Unknown exports fail closed. */
export function getElementAdapter(exportId: string): ElementAdapterDefinition | null {
  return Object.prototype.hasOwnProperty.call(adapters, exportId)
    ? adapters[exportId as keyof typeof adapters]
    : null;
}

/** Read-only catalogue of adapters actually registered in this source build. */
export const ELEMENT_ADAPTERS: readonly ElementAdapterDefinition[] = Object.values(adapters);
