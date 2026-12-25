#!/usr/bin/env node
import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { extname } from "node:path";

const event = process.env.GITHUB_EVENT_NAME ?? "";
const before = process.env.GITHUB_EVENT_BEFORE ?? "";
const baseRef = process.env.GITHUB_BASE_REF ?? "";
const base = process.env.TYPOGRAPHY_GUARD_BASE
  ?? (event === "pull_request" && baseRef ? `origin/${baseRef}` : before && !/^0+$/.test(before) ? before : "HEAD^");

let diff;
try {
  diff = execFileSync("git", ["diff", "--unified=0", "--no-ext-diff", `${base}...HEAD`], { encoding: "utf8" });
} catch {
  console.error(`Semantic typography guard could not compare ${base} with HEAD. Ensure CI fetches full Git history.`);
  process.exit(2);
}

const registryPath = "src/shared/frontend/ui/src/typography/index.tsx";
const registrySource = readFileSync(registryPath, "utf8");
const registryBlock = registrySource.match(/export const TYPOGRAPHY_ROLE_IDS = \[([\s\S]*?)\] as const/);
if (!registryBlock) {
  console.error(`Could not read the semantic typography role registry at ${registryPath}.`);
  process.exit(2);
}
const registeredRoles = new Set([...registryBlock[1].matchAll(/"([a-z][a-z-]+)"/g)].map((match) => match[1]));

const serverContractPath = "src/server/EAOS.Contracts/UserSettings/UserSettingContracts.cs";
const serverContractSource = readFileSync(serverContractPath, "utf8");
const serverRoleBlock = serverContractSource.match(/private static readonly HashSet<string> RoleIds = new\\(StringComparer\\.Ordinal\\)\\s*\\{([\\s\\S]*?)\\};/);
if (!serverRoleBlock) {
  console.error(`Could not read the server semantic typography role contract at ${serverContractPath}.`);
  process.exit(2);
}
const serverRoles = new Set([...serverRoleBlock[1].matchAll(/"([a-z][a-z-]+)"/g)].map((match) => match[1]));
const rolesMissingOnServer = [...registeredRoles].filter((role) => !serverRoles.has(role));
const rolesMissingInFrontend = [...serverRoles].filter((role) => !registeredRoles.has(role));
if (rolesMissingOnServer.length || rolesMissingInFrontend.length) {
  console.error("Frontend and server semantic typography role registries differ.");
  if (rolesMissingOnServer.length) console.error(`Missing on server: ${rolesMissingOnServer.join(", ")}`);
  if (rolesMissingInFrontend.length) console.error(`Missing in frontend: ${rolesMissingInFrontend.join(", ")}`);
  process.exit(1);
}

const sourceExtensions = new Set([".ts", ".tsx", ".js", ".jsx", ".css", ".scss", ".html"]);
const contractFiles = [
  /^scripts\/semantic-typography-guard\.mjs$/,
  /^src\/shared\/frontend\/ui\/src\/typography\//,
  /^src\/shared\/frontend\/ui\/src\/form-control\.ts$/,
  /^src\/shared\/frontend\/ui\/src\/theme-context\.tsx$/,
  /^src\/shared\/frontend\/design-tokens\//
];
const sizePatterns = [
  { name: "CSS font-size declaration", regex: /\bfont-size\s*:\s*(?!\s*var\(\s*--eaos-(?:role|typography)-)/i },
  { name: "inline fontSize declaration", regex: /\bfontSize\s*:\s*(?!\s*["\x60]?\s*var\(\s*--eaos-(?:role|typography)-)/ },
  { name: "Tailwind font-size utility", regex: /(?:^|[\s"'\x60])(?:tw:)?text-(?:xs|sm|base|lg|xl|[2-9]xl)(?=$|[\s"'\x60])/ },
  { name: "arbitrary Tailwind font-size utility", regex: /(?:^|[\s"'\x60])(?:tw:)?text-\[(?:length:)?[^\]]*(?:px|rem|em)\](?=$|[\s"'\x60])/ }
];

const violations = [];
let currentPath = "";
for (const line of diff.split("\n")) {
  if (line.startsWith("+++ b/")) {
    currentPath = line.slice(6);
    continue;
  }
  if (!line.startsWith("+") || line.startsWith("+++")) continue;
  if (!currentPath || !sourceExtensions.has(extname(currentPath))) continue;
  if (contractFiles.some((pattern) => pattern.test(currentPath))) continue;
  if (/\.test\.[cm]?[jt]sx?$/.test(currentPath) || /\.(spec|test)\.[cm]?[jt]sx?$/.test(currentPath)) continue;

  const source = line.slice(1);
  for (const pattern of sizePatterns) {
    if (pattern.regex.test(source)) {
      violations.push({ path: currentPath, rule: pattern.name, source: source.trim() });
    }
  }

  const roleAttributes = [
    ...source.matchAll(/data-typography-role\s*=\s*"([^"]+)"/g),
    ...source.matchAll(/data-typography-role\s*=\s*'([^']+)'/g),
    ...source.matchAll(/data-typography-role\s*=\s*\{([^}]+)\}/g)
  ];
  for (const attribute of roleAttributes) {
    const values = [...attribute[1].matchAll(/["']([a-z][a-z-]+)["']/g)].map((match) => match[1]);
    for (const value of values) {
      if (!registeredRoles.has(value)) {
        violations.push({ path: currentPath, rule: "unregistered semantic typography role", source: value });
      }
    }
  }
}

if (violations.length > 0) {
  console.error("Semantic typography guard failed. Use a registered @eaos/ui Typography variant or a shared component role; do not add arbitrary font sizes.");
  for (const violation of violations) console.error(`- ${violation.path}: ${violation.rule}: ${violation.source}`);
  process.exit(1);
}

console.log(`Semantic typography guard passed. Frontend and server registries match across ${registeredRoles.size} roles; added source lines satisfy the typography rules.`);
