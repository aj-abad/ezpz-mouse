// Builds the portable Windows agent and configurator. Each executable includes the page and native webview libraries.
// Output: artifacts/portable/ezpz-agent.exe and ezpz-configurator.exe
import { execFileSync, execSync } from "node:child_process";
import { copyFileSync, mkdirSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const desktop = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const project = join(desktop, "..", "agent", "EzPz.Agent");
const publish = join(project, "bin", "portable");
const out = join(desktop, "..", "artifacts", "portable");

execSync("pnpm generate", { cwd: desktop, stdio: "inherit" });

// Add vswhere for the native AOT linker. On Windows, a plain copy of process.env
// can hold both Path and PATH, and the latter can hide the directory containing dotnet.
const installer = join(
  process.env["ProgramFiles(x86)"] ?? "C:\\Program Files (x86)",
  "Microsoft Visual Studio",
  "Installer",
);
process.env.PATH = `${installer};${process.env.PATH ?? ""}`;
execFileSync(
  "dotnet",
  [
    "publish",
    project,
    "-c",
    "Release",
    "-r",
    "win-x64",
    "-p:Portable=true",
    "-o",
    publish,
    "-nologo",
    "-v",
    "quiet",
  ],
  { stdio: "inherit" },
);

// Keep debug symbols and duplicate native libraries in the build directory.
mkdirSync(out, { recursive: true });
for (const name of ["ezpz-agent.exe", "ezpz-configurator.exe"]) {
  const executable = join(out, name);
  copyFileSync(join(publish, "ezpz-agent.exe"), executable);
  console.log(`Portable build: ${executable}`);
}
