import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";
import * as ui from "@eaos/ui";

function readRepoFile(fromRepoRoot: string, fromStudio: string) {
  const candidates = [resolve(process.cwd(), fromRepoRoot), resolve(process.cwd(), fromStudio)];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error(`Missing ${fromRepoRoot}`);
  return { path: found, text: readFileSync(found, "utf8") };
}

describe("canonical Lookup architecture", () => {
  it("exports exactly one public Lookup from @eaos/ui and does not export Combobox/Command/Popover", () => {
    expect(typeof ui.Lookup).toBe("function");
    expect(Object.keys(ui)).toContain("Lookup");
    expect(Object.keys(ui)).not.toContain("Combobox");
    expect(Object.keys(ui)).not.toContain("Command");
    expect(Object.keys(ui)).not.toContain("CommandInput");
    expect(Object.keys(ui)).not.toContain("Popover");
    expect(Object.keys(ui)).not.toContain("LookupField");
    expect(Object.keys(ui)).not.toContain("SearchInput");
  });

  it("keeps foundation Popover/Command internal and hosts a single Lookup source file", () => {
    const lookup = readRepoFile("src/shared/frontend/ui/src/lookup.tsx", "../../../../src/shared/frontend/ui/src/lookup.tsx");
    const popover = readRepoFile(
      "src/shared/frontend/ui/src/foundation/popover.tsx",
      "../../../../src/shared/frontend/ui/src/foundation/popover.tsx"
    );
    const command = readRepoFile(
      "src/shared/frontend/ui/src/foundation/command.tsx",
      "../../../../src/shared/frontend/ui/src/foundation/command.tsx"
    );
    expect(lookup.text).toContain('from "./foundation/popover"');
    expect(lookup.text).toContain('from "./foundation/command"');
    expect(lookup.text).toContain("CommandInput");
    expect(lookup.text).not.toMatch(/export function SearchInput/);
    expect(lookup.text).not.toMatch(/onOpenAutoFocus/);
    expect(lookup.text).not.toMatch(/preventDefault\s*\(/);
    expect(lookup.text).not.toMatch(/onKeyDown/);
    expect(lookup.text).not.toMatch(/tabIndex\s*=/);
    expect(popover.text).toContain("@radix-ui/react-popover");
    expect(command.text).toContain("cmdk");
    expect(popover.text).toContain("Internal shadcn/Radix Popover adapter");
    expect(command.text).toContain("Internal shadcn/cmdk Command adapter");
    expect(popover.text).not.toMatch(/onOpenAutoFocus/);
    expect(popover.text).not.toMatch(/preventDefault\s*\(/);
  });

  it("routes FormView to the canonical Lookup and removes LookupField", () => {
    const formView = readRepoFile(
      "src/clients/web/application/src/engines/FormView.tsx",
      "../../../../src/clients/web/application/src/engines/FormView.tsx"
    );
    expect(formView.text).toMatch(/import \{[^}]*Lookup[^}]*\} from "@eaos\/ui"/);
    expect(formView.text).not.toMatch(/function LookupField\b/);
    expect(formView.text).not.toMatch(/data-lookup-field/);
    expect(formView.text).toContain("<Lookup");
    expect(formView.text).toContain("Choose");
  });

  it("keeps foundation packages isolated to @eaos/ui", () => {
    const uiPackage = JSON.parse(
      readRepoFile("src/shared/frontend/ui/package.json", "../../../../src/shared/frontend/ui/package.json").text
    ) as { dependencies?: Record<string, string> };
    expect(uiPackage.dependencies?.["@radix-ui/react-popover"]).toBeTruthy();
    expect(uiPackage.dependencies?.cmdk).toBeTruthy();

    const application = JSON.parse(
      readRepoFile("src/clients/web/application/package.json", "../../../../src/clients/web/application/package.json").text
    ) as { dependencies?: Record<string, string> };
    const studio = JSON.parse(
      readRepoFile("src/clients/web/druchi-studio/package.json", "./package.json").text
    ) as { dependencies?: Record<string, string> };
    expect(application.dependencies?.["@radix-ui/react-popover"]).toBeUndefined();
    expect(application.dependencies?.cmdk).toBeUndefined();
    expect(studio.dependencies?.["@radix-ui/react-popover"]).toBeUndefined();
    expect(studio.dependencies?.cmdk).toBeUndefined();
  });
});
