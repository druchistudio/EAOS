export const defaultDesignTokens = {
  color: {
    primary: "#2563eb",
    accent: "#14b8a6",
    surface: "#ffffff",
    background: "#f5f7fb"
  },
  radius: { sm: "6px", md: "12px", lg: "16px" }
} as const;
export type DesignTokens = typeof defaultDesignTokens;
