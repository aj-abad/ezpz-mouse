// Builds the portable Windows app: one executable with the agent, the page and the native webview libraries.
// Run it with `pnpm build` from the repo root. Output: artifacts/portable/ezPz.exe
import { execFileSync, execSync } from "node:child_process";
import { copyFileSync, mkdirSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const desktop = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const project = join(desktop, "..", "agent", "EzPz.Agent");
const publish = join(project, "bin", "portable");
const command = join(desktop, "..", "agent", "EzPz.Command");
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
const dotnetPublish = (source, output, ...options) =>
  execFileSync(
    "dotnet",
    [
      "publish",
      source,
      "-c",
      "Release",
      "-r",
      "win-x64",
      ...options,
      "-o",
      output,
      "-nologo",
      "-v",
      "quiet",
    ],
    { stdio: "inherit" },
  );
// The ezpz command first, as the agent carries it.
dotnetPublish(command, join(command, "bin", "portable"));
dotnetPublish(project, publish, "-p:Portable=true");

// Keep debug symbols and duplicate native libraries in the build directory.
mkdirSync(out, { recursive: true });
const executable = join(out, "ezPz.exe");
copyFileSync(join(publish, "ezpz-agent.exe"), executable);
console.log(`Portable build: ${executable}`);
