/**
 * Internal shadcn/cmdk Command adapter. Not part of the public DruChi Elements API.
 * Used only as the Combobox list/search surface inside Lookup.
 */
import * as React from "react";
import { Command as CommandPrimitive } from "cmdk";
import { composeClassNames, inputTextStyle } from "../form-control";

export function Command({ className, style, ...props }: React.ComponentPropsWithoutRef<typeof CommandPrimitive>) {
  return (
    <CommandPrimitive
      className={composeClassNames("eaos-lookup-command", className)}
      style={{
        display: "flex",
        height: "100%",
        width: "100%",
        flexDirection: "column",
        overflow: "hidden",
        background: "var(--color-surface, #ffffff)",
        color: "var(--color-foreground, #111111)",
        ...style
      }}
      {...props}
    />
  );
}

export function CommandInput({ className, style, ...props }: React.ComponentPropsWithoutRef<typeof CommandPrimitive.Input>) {
  return (
    <div
      className="eaos-lookup-command-input"
      style={{
        display: "flex",
        alignItems: "center",
        borderBottom: "1px solid var(--color-muted-foreground, #334155)",
        padding: "0 8px"
      }}
      cmdk-input-wrapper=""
    >
      <CommandPrimitive.Input
        className={composeClassNames("eaos-lookup-command-search", className)}
        style={{
          ...inputTextStyle,
          flex: 1,
          width: "100%",
          minHeight: "36px",
          border: "none",
          outline: "none",
          background: "transparent",
          color: "var(--color-foreground, #111111)",
          padding: "8px 4px",
          ...style
        }}
        {...props}
      />
    </div>
  );
}

export function CommandList({ className, style, ...props }: React.ComponentPropsWithoutRef<typeof CommandPrimitive.List>) {
  return (
    <CommandPrimitive.List
      className={composeClassNames("eaos-lookup-command-list", className)}
      style={{
        maxHeight: "15rem",
        overflowY: "auto",
        overflowX: "hidden",
        ...style
      }}
      {...props}
    />
  );
}

export function CommandEmpty({ className, style, ...props }: React.ComponentPropsWithoutRef<typeof CommandPrimitive.Empty>) {
  return (
    <CommandPrimitive.Empty
      className={composeClassNames("eaos-lookup-command-empty", className)}
      style={{
        ...inputTextStyle,
        padding: "12px 8px",
        textAlign: "center",
        color: "var(--color-placeholder-foreground, #475569)",
        ...style
      }}
      {...props}
    />
  );
}

export function CommandGroup({ className, style, ...props }: React.ComponentPropsWithoutRef<typeof CommandPrimitive.Group>) {
  return (
    <CommandPrimitive.Group
      className={composeClassNames("eaos-lookup-command-group", className)}
      style={{
        overflow: "hidden",
        padding: "4px",
        ...style
      }}
      {...props}
    />
  );
}

export function CommandItem({ className, style, ...props }: React.ComponentPropsWithoutRef<typeof CommandPrimitive.Item>) {
  return (
    <CommandPrimitive.Item
      className={composeClassNames("eaos-lookup-command-item", className)}
      style={{
        ...inputTextStyle,
        position: "relative",
        display: "flex",
        cursor: "pointer",
        userSelect: "none",
        alignItems: "center",
        gap: "8px",
        borderRadius: "4px",
        padding: "8px",
        outline: "none",
        ...style
      }}
      {...props}
    />
  );
}
