import { readdir, readFile } from "node:fs/promises";
import path from "node:path";
import process from "node:process";

const root = process.cwd();
const errors = [];
const projects = new Map();

async function walk(directory) {
  let entries;
  try {
    entries = await readdir(directory, { withFileTypes: true });
  } catch {
    return;
  }

  for (const entry of entries) {
    if (["node_modules", "bin", "obj", ".git", "artifacts"].includes(entry.name)) continue;
    const absolute = path.join(directory, entry.name);
    if (entry.isDirectory()) {
      await walk(absolute);
    } else if (entry.isFile() && entry.name.endsWith(".csproj")) {
      const relative = path.relative(root, absolute).replaceAll(path.sep, "/");
      const source = await readFile(absolute, "utf8");
      const references = [...source.matchAll(/<ProjectReference\s+Include="([^"]+)"/g)]
        .map((match) => path.normalize(path.resolve(path.dirname(absolute), match[1].replaceAll("\\", "/"))));
      projects.set(relative, references);
    }
  }
}

function projectByName(name) {
  return [...projects.keys()].find((project) => path.basename(project, ".csproj") === name);
}

function referencesOf(project) {
  return (projects.get(project) ?? []).map((absolute) =>
    [...projects.keys()].find((candidate) => path.resolve(root, candidate) === absolute) ?? absolute
  );
}

function expectReferences(projectName, allowedNames) {
  const project = projectByName(projectName);
  if (!project) {
    errors.push(`Required project ${projectName} was not found.`);
    return;
  }

  const actual = referencesOf(project);
  const allowed = new Set(allowedNames.map(projectByName).filter(Boolean));
  for (const reference of actual) {
    if (!allowed.has(reference)) {
      errors.push(`${project}: unexpected project dependency ${reference}`);
    }
  }
}

await walk(path.join(root, "src"));

expectReferences("EAOS.Contracts", []);
expectReferences("EAOS.Core", [
  "EAOS.Contracts",
  "EAOS.Metadata",
  "EAOS.ModulePlatform",
  "EAOS.PluginPlatform",
]);
expectReferences("EAOS.Metadata", ["EAOS.Contracts"]);
expectReferences("EAOS.ModulePlatform", ["EAOS.Contracts"]);
expectReferences("EAOS.PluginPlatform", ["EAOS.Contracts"]);
expectReferences("EAOS.PluginPackaging", ["EAOS.Contracts"]);
expectReferences("EAOS.SaaSManagement", ["EAOS.Contracts"]);
expectReferences("EAOS.Plugins.GST", ["EAOS.Contracts", "EAOS.PluginPlatform"]);
expectReferences("EAOS.DruChi.Studio", ["EAOS.Core"]);
expectReferences("EAOS.Host", [
  "EAOS.Core",
  "EAOS.DruChi.Studio",
  "EAOS.Infrastructure",
  "EAOS.PluginRegistry",
  "EAOS.PluginInstallation",
  "EAOS.Plugins.GST",
]);

for (const [project] of projects) {
  const isClientOrShared = project.startsWith("src/clients/") || project.startsWith("src/shared/");
  if (isClientOrShared) {
    for (const reference of referencesOf(project)) {
      if (reference.includes("/src/server/")) {
        errors.push(`${project}: client/shared project references server project ${reference}`);
      }
    }
  }

  if (project.startsWith("src/EAOS.Plugins/")) {
    for (const reference of referencesOf(project)) {
      if (
        reference.includes("/EAOS.Host/") ||
        reference.includes("/EAOS.SaaSManagement.Host/") ||
        reference.includes("/EAOS.Infrastructure/") ||
        reference.startsWith("src/EAOS.Plugins/")
      ) {
        errors.push(`${project}: plugin crosses a host, infrastructure or sibling-plugin boundary through ${reference}`);
      }
    }
  }
}

if (errors.length > 0) {
  console.error("EAOS architecture dependency guard failed:");
  for (const error of errors) console.error(` - ${error}`);
  process.exitCode = 1;
} else {
  console.log(`EAOS architecture dependency guard passed across ${projects.size} .NET projects.`);
  console.log("Core exposes the governed application-neutral server capability assemblies.");
  console.log("Studio and Host consume generic metadata, module and plugin-platform capabilities through Core.");
  console.log("Client/shared-to-server and plugin-to-host/infrastructure/sibling-plugin references are absent.");
}
