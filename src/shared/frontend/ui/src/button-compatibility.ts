import { BUTTON_TOKEN_REQUIREMENTS, TOKEN_CONTRACT_VERSION } from "@eaos/design-tokens";

export const BUTTON_COMPATIBILITY = {
  id: "Button",
  package: "@eaos/ui",
  introducedVersion: "0.1.0",
  props: ["variant", "size", "className"],
  inheritedAttributes: "Native HTML button attributes except size",
  defaults: {
    variant: "default",
    size: "md",
    type: "button"
  },
  minimumTokenContract: TOKEN_CONTRACT_VERSION,
  contexts: ["admin", "cms"],
  requiredTokenKeys: BUTTON_TOKEN_REQUIREMENTS.requiredKeys,
  keyboard: "Tab moves focus in DOM order. Enter and Space activate the native button.",
  focus: "A visible focus-visible ring uses the active theme context focus color.",
  deprecation: "none",
  breakingChange: "none"
} as const;
