import { useState } from "react";
import { TYPOGRAPHY_SCALES, type ThemeContextName, type TokenInputValue } from "@eaos/design-tokens";
import { Button, ThemeProvider, useTheme } from "@eaos/ui";

const variants = [
  ["default", "Default"],
  ["secondary", "Secondary"],
  ["outline", "Outline"],
  ["ghost", "Ghost"]
] as const;

const sizes = [
  ["sm", "Small"],
  ["md", "Medium"],
  ["lg", "Large"]
] as const;

export default function ButtonPreview() {
  const [clicks, setClicks] = useState(0);

  return <>
    <div className="page-heading">
      <div>
        <div className="eyebrow">DRUCHI ELEMENTS</div>
        <h1>Button Preview</h1>
        <p>The public Button exported from @eaos/ui. Tab to a button, then press Enter or Space.</p>
      </div>
    </div>

    <div className="two-col">
      <section className="panel">
        <div className="panel-head"><div><h3>Variants</h3><p>Medium size</p></div></div>
        <div className="preview-row">
          {variants.map(([variant, label]) => (
            <Button key={variant} variant={variant} size="md">{label}</Button>
          ))}
        </div>
      </section>

      <section className="panel">
        <div className="panel-head"><div><h3>Sizes</h3><p>Default variant</p></div></div>
        <div className="preview-row">
          {sizes.map(([size, label]) => (
            <Button key={size} variant="default" size={size}>{label}</Button>
          ))}
        </div>
      </section>
    </div>

    <section className="panel" style={{ marginTop: 16 }}>
      <div className="panel-head"><div><h3>States</h3><p>Click, keyboard, and disabled</p></div></div>
      <div className="preview-row">
        <Button variant="default" size="md" onClick={() => setClicks(count => count + 1)}>Count clicks</Button>
        <Button variant="secondary" size="md" disabled onClick={() => setClicks(count => count + 1)}>Disabled</Button>
      </div>
      <p className="preview-feedback">Clicks: {clicks}</p>
    </section>

    <section className="panel" style={{ marginTop: 16 }}>
      <div className="panel-head">
        <div>
          <h3>Theme contexts</h3>
          <p>The same public Button in an Admin root and a CMS root. The gallery above stays on the temporary Studio preview theme.</p>
        </div>
      </div>
      <div className="two-col">
        <ThemeRoot context="admin" />
        <ThemeRoot context="cms" />
      </div>
      <div className="two-col" style={{ marginTop: 16 }}>
        <ScaleGroup context="admin" />
        <ScaleGroup context="cms" />
      </div>
    </section>
  </>;
}

const color = (value: string): TokenInputValue => ({ kind: "color", value });

const contextThemes: Record<ThemeContextName, { title: string; primary: string; outline: string; overrides: Record<string, TokenInputValue> }> = {
  admin: {
    title: "Admin theme",
    primary: "Admin primary",
    outline: "Admin outline",
    overrides: {
      "color.primary": color("#2563eb"),
      "color.accent": color("#14b8a6"),
      "color.background": color("#f5f7fb"),
      "color.surface": color("#ffffff"),
      "color.focus": color("#2563eb")
    }
  },
  cms: {
    title: "CMS theme",
    primary: "CMS primary",
    outline: "CMS outline",
    overrides: {
      "color.primary": color("#7c3aed"),
      "color.accent": color("#c2410c"),
      "color.background": color("#fdf4ff"),
      "color.surface": color("#fff7ed"),
      "color.focus": color("#7c3aed")
    }
  }
};

function ThemeRoot({ context }: { context: ThemeContextName }) {
  const theme = contextThemes[context];
  return (
    <ThemeProvider context={context} mode="applied" contextOverrides={theme.overrides}>
      <ThemeRootBody context={context} />
    </ThemeProvider>
  );
}

function ThemeRootBody({ context }: { context: ThemeContextName }) {
  const theme = useTheme();
  const copy = contextThemes[context];
  return (
    <div>
      <h3>{copy.title}</h3>
      <p data-token="background">Background {theme.values["color.background"]}</p>
      <div data-token="surface" style={{ backgroundColor: theme.values["color.surface"], padding: 8 }}>
        Surface {theme.values["color.surface"]}
      </div>
      <div data-token="accent" style={{ backgroundColor: theme.values["color.accent"], color: theme.values["color.accentForeground"], padding: 8 }}>
        Accent {theme.values["color.accent"]}
      </div>
      <p>Theme scale {theme.values["typography.scale"]}</p>
      <div className="preview-row">
        <Button variant="default" size="md">{copy.primary}</Button>
        <Button variant="outline" size="md">{copy.outline}</Button>
      </div>
    </div>
  );
}

function ScaleGroup({ context }: { context: ThemeContextName }) {
  const copy = contextThemes[context];
  return (
    <div data-scale-context={context}>
      <h3>{copy.title} scales</h3>
      {TYPOGRAPHY_SCALES.map((option) => (
        <ThemeProvider
          key={option.id}
          context={context}
          mode="applied"
          contextOverrides={{
            ...copy.overrides,
            "typography.scale": { kind: "number", value: option.multiplier }
          }}
        >
          <ScaleSample id={option.id} label={`${context === "admin" ? "Admin" : "CMS"} ${option.id}`} />
        </ThemeProvider>
      ))}
    </div>
  );
}

function ScaleSample({ id, label }: { id: string; label: string }) {
  const theme = useTheme();
  return (
    <div data-scale-sample={id} style={{ marginTop: 8 }}>
      <p style={{ fontSize: "var(--eaos-font-body)" }}>Active scale {theme.values["typography.scale"]}</p>
      <Button variant="default" size="md">{label}</Button>
    </div>
  );
}
