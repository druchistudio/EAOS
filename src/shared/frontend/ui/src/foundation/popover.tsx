/**
 * Internal shadcn/Radix Popover adapter. Not part of the public DruChi Elements API.
 * Consumers must use Lookup (or other public controls), never these primitives directly.
 */
import * as React from "react";
import * as PopoverPrimitive from "@radix-ui/react-popover";
import { composeClassNames } from "../form-control";

export const Popover = PopoverPrimitive.Root;
export const PopoverTrigger = PopoverPrimitive.Trigger;
export const PopoverAnchor = PopoverPrimitive.Anchor;

export const PopoverContent = React.forwardRef<
  React.ElementRef<typeof PopoverPrimitive.Content>,
  React.ComponentPropsWithoutRef<typeof PopoverPrimitive.Content>
>(function PopoverContent({ className, align = "start", sideOffset = 4, style, ...props }, ref) {
  return (
    <PopoverPrimitive.Portal>
      <PopoverPrimitive.Content
        ref={ref}
        align={align}
        sideOffset={sideOffset}
        className={composeClassNames("eaos-lookup-popover", className)}
        style={{
          zIndex: 80,
          width: "var(--radix-popover-trigger-width, 100%)",
          maxHeight: "min(20rem, var(--radix-popover-content-available-height, 20rem))",
          overflow: "hidden",
          borderRadius: "6px",
          border: "1px solid var(--color-muted-foreground, #334155)",
          background: "var(--color-surface, #ffffff)",
          color: "var(--color-foreground, #111111)",
          boxShadow: "0 8px 24px color-mix(in srgb, var(--color-foreground, #111111) 16%, transparent)",
          outline: "none",
          ...style
        }}
        {...props}
      />
    </PopoverPrimitive.Portal>
  );
});
