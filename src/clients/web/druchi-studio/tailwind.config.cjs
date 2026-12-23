/** @type {import('tailwindcss').Config} */
module.exports = {
  prefix: "tw-",
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
    "../../../shared/frontend/ui/src/**/*.{js,ts,jsx,tsx}",
    "../../../shared/frontend/entity-workspace/src/**/*.{js,ts,jsx,tsx}",
    "../../../shared/frontend/identity-ui-kit/src/**/*.{js,ts,jsx,tsx}"
  ],
  theme: {
    extend: {
      colors: {
        primary: "var(--color-primary)",
        "primary-foreground": "var(--color-primary-foreground)",
        secondary: "var(--color-secondary)",
        "secondary-foreground": "var(--color-secondary-foreground)",
        accent: "var(--color-accent)",
        "accent-foreground": "var(--color-accent-foreground)",
        background: "var(--color-background)",
        input: "var(--color-input)"
      }
    }
  },
  plugins: []
};
