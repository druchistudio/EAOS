import React, { type ButtonHTMLAttributes } from "react";
import type { DruChiElementVariant } from "./index";

type ButtonSize = "sm" | "md" | "lg";

export interface ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, "size"> {
  variant?: DruChiElementVariant;
  size?: ButtonSize;
}

const buttonBaseClass =
  "inline-flex items-center justify-center gap-2 whitespace-normal rounded-md font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50";

const buttonVariantClass: Record<DruChiElementVariant, string> = {
  default: "bg-primary text-primary-foreground shadow-sm hover:bg-primary/90",
  secondary: "bg-secondary text-secondary-foreground shadow-sm hover:bg-secondary/80",
  outline: "border border-input bg-background shadow-sm hover:bg-accent hover:text-accent-foreground",
  ghost: "hover:bg-accent hover:text-accent-foreground"
};

const buttonSizeClass: Record<ButtonSize, string> = {
  sm: "min-h-8 rounded-md px-3 text-[length:calc(0.75*var(--eaos-font-body,1rem))]",
  md: "min-h-9 px-4 py-2 text-[length:calc(0.875*var(--eaos-font-body,1rem))]",
  lg: "min-h-10 rounded-md px-6 text-[length:calc(0.875*var(--eaos-font-body,1rem))]"
};

const buttonFontSize: Record<ButtonSize, string> = {
  sm: "calc(0.75 * var(--eaos-font-body, 1rem))",
  md: "calc(0.875 * var(--eaos-font-body, 1rem))",
  lg: "calc(0.875 * var(--eaos-font-body, 1rem))"
};

function composeClassNames(...parts: Array<string | undefined>): string {
  return parts.filter((part) => part !== undefined && part.trim().length > 0).join(" ");
}

export function Button({
  variant = "default",
  size = "md",
  type = "button",
  className,
  style,
  ...props
}: ButtonProps) {
  return (
    <button
      type={type}
      data-variant={variant}
      data-size={size}
      className={composeClassNames(buttonBaseClass, buttonVariantClass[variant], buttonSizeClass[size], className)}
      style={{ fontSize: buttonFontSize[size], ...style }}
      {...props}
    />
  );
}
