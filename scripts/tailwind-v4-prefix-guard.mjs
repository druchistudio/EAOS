#!/usr/bin/env node
import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { extname } from "node:path";

const extensions = new Set([".ts", ".tsx", ".js", ".jsx", ".html", ".css", ".scss"]);
const files = execFileSync("git", ["ls-files", "-z"], { encoding: "utf8" })
  .split("\0")
  .filter((file) => file && extensions.has(extname(file)));

const customClassNames = new Set([
  // Application/component CSS hooks; these are not Tailwind utilities.
  "list-cards", "list-card", "list-card-head", "list-card-value", "list-badge", "list-actions", "list-menu",
  "text-link", "table-panel", "row-actions", "block-only",
  "top-more", "top-action-cluster", "top-account", "top-account-trigger", "top-avatar", "top-account-name", "top-account-menu"
]);

const utilityRoots = [
  "sr-only", "not-sr-only", "flex", "inline-flex", "grid", "inline-grid", "block", "inline-block", "inline", "hidden",
  "static", "fixed", "absolute", "relative", "sticky", "visible", "invisible",
  "items-", "justify-", "content-", "self-", "place-", "gap-", "space-x-", "space-y-",
  "p-", "px-", "py-", "pt-", "pr-", "pb-", "pl-", "ps-", "pe-", "m-", "mx-", "my-", "mt-", "mr-", "mb-", "ml-", "ms-", "me-",
  "w-", "min-w-", "max-w-", "h-", "min-h-", "max-h-", "size-", "basis-", "grow", "shrink", "order-",
  "text-", "font-", "leading-", "tracking-", "uppercase", "lowercase", "capitalize", "normal-case", "italic", "not-italic",
  "bg-", "border", "rounded", "shadow", "ring", "outline", "opacity-", "overflow-", "overscroll-", "z-", "inset-", "top-", "right-", "bottom-", "left-", "start-", "end-",
  "cursor-", "select-", "pointer-events-", "whitespace-", "break-", "truncate", "object-", "aspect-",
  "transition", "duration-", "ease-", "delay-", "animate-", "transform", "translate-", "scale-", "rotate-", "skew-", "origin-",
  "fill-", "stroke-", "decoration-", "underline", "no-underline", "list-", "table-", "columns-", "float-", "clear-",
  "col-", "row-", "auto-", "scroll-", "snap-", "accent-", "appearance-", "caret-", "resize"
];

function looksLikeUtility(value) {
  const candidate = value.replace(/^!/, "").replace(/^-/, "");
  return utilityRoots.some((root) => candidate === root || candidate.startsWith(root));
}

function inspectToken(token, path, line, violations) {
  const clean = token.trim().replace(/^["']|["']$/g, "");
  if (!clean || clean.startsWith("--") || customClassNames.has(clean)) return;
  const hasConfiguredPrefix = clean.startsWith("tw:");
  const utilityToken = hasConfiguredPrefix ? clean.slice(3) : clean;
  const utility = utilityToken.split(":").at(-1) ?? "";
  if (!looksLikeUtility(utility)) return;
  if (hasConfiguredPrefix) return;
  violations.push({ path, line, token: clean });
}

const violations = [];
for (const path of files) {
  const source = readFileSync(path, "utf8");
  const lines = source.split(/\r?\n/);
  lines.forEach((line, index) => {
    const classExpressions = [
      ...line.matchAll(/\b(?:class|className|classNames)\s*=\s*(?:"([^"]*)"|'([^']*)')/g)
    ];
    for (const match of classExpressions) {
      const value = match[1] ?? match[2] ?? "";
      for (const token of value.split(/\s+/)) inspectToken(token, path, index + 1, violations);
    }
    const apply = line.match(/@apply\s+([^;}]*)/);
    if (apply) for (const token of apply[1].split(/\s+/)) inspectToken(token, path, index + 1, violations);
  });
}

if (violations.length) {
  console.error("Tailwind v4 prefix guard failed. Tailwind utilities must use the configured tw: prefix.");
  for (const item of violations) console.error("- " + item.path + ":" + item.line + ": " + item.token);
  process.exit(1);
}
console.log("Tailwind v4 prefix guard passed across " + files.length + " tracked source/style files.");
