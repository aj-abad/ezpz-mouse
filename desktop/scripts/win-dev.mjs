// Develops against the real mouse on Windows: `pnpm win:dev` from the repo root, Ctrl+C to end.
//   Page changes    hot reload in the agent's own Photino window, from the Nuxt dev server.
//   Agent changes   rebuild, then replace the running agent; one that doesn't compile leaves the last good one running.
// Takes the mouse over from the installed agent, if one is running, and starts that one again at the end.
// `pnpm ui` drives the window; `pnpm ui show` reopens it once closed.
import { execFileSync, spawn } from "node:child_process";
import { once } from "node:events";
import { cpSync, rmSync, watch } from "node:fs";
import { dirname, join, resolve, sep } from "node:path";
import { createInterface } from "node:readline";
import { setTimeout as sleep } from "node:timers/promises";
import { fileURLToPath } from "node:url";

const desktop = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const agentRoot = resolve(desktop, "..", "agent");
const agentProject = join(agentRoot, "EzPz.Agent");
const buildDir = join(agentProject, "bin", "Debug", "net10.0");
// Windows locks a running executable, so the agent runs from a copy and the build output stays writable.
const runDir = join(desktop, "build", "win-dev");
const agentExe = join(runDir, "ezpz-agent.exe");
const pageUrl = "http://127.0.0.1:3000";

const ending = new AbortController();
const ended = once(ending.signal, "abort");
let server = null;
let agent = null;
let windowOpen = true;
let production = null;

const log = (message) => console.log(`[win:dev] ${message}`);

async function run(command, args, options = {}) {
  const child = spawn(command, args, { stdio: "inherit", windowsHide: true, ...options });
  const [code] = await once(child, "exit");
  return code;
}

/** Executables of the ezPz agents running now, whatever they've been renamed to. */
function runningAgents() {
  // Builds from before the product was named carry the assembly's name.
  const script =
    "[Console]::OutputEncoding = [Text.Encoding]::UTF8; " +
    "Get-Process | Where-Object { $_.Product -in 'ezPz', 'ezpz-agent' } | ForEach-Object Path | Sort-Object -Unique; exit 0";
  const output = execFileSync("powershell.exe", ["-NoProfile", "-Command", script], {
    encoding: "utf8",
    windowsHide: true,
  });
  return output.split(/\r?\n/).filter(Boolean);
}

const isDevBuild = (path) =>
  [agentRoot, runDir].some((dir) => path.toLowerCase().startsWith(dir.toLowerCase() + sep));

/** Has the agent exit by itself, which hands the mouse its buttons back. */
async function stopAgent(executable) {
  return (await run(executable, ["--stop"], { stdio: "ignore", timeout: 15_000 })) === 0;
}

async function takeOver(executables) {
  for (const executable of executables)
    if (!(await stopAgent(executable))) throw new Error(`${executable} didn't stop`);
}

const buildAgent = async () =>
  (await run("dotnet", ["build", agentProject, "-c", "Debug", "-v", "quiet", "-nologo"])) === 0;

async function stopDevAgent() {
  const child = agent;
  if (!child) return;
  // Not reported as an unexpected exit.
  agent = null;
  if (child.exitCode !== null || child.signalCode !== null) return;
  const exited = once(child, "exit");
  await stopAgent(agentExe);
  const gone = await Promise.race([exited, sleep(3000, null)]);
  if (gone) return;
  log("The agent didn't stop when asked; ending it. Its buttons may stay diverted until the next.");
  child.kill();
  await exited;
}

function startDevAgent() {
  rmSync(runDir, { recursive: true, force: true, maxRetries: 10, retryDelay: 100 });
  cpSync(buildDir, runDir, { recursive: true });
  const child = spawn(agentExe, ["--worker", ...(windowOpen ? ["--window"] : [])], {
    env: { ...process.env, EZPZ_DEV: "1", EZPZ_AUTOMATION: "1", EZPZ_UI_URL: pageUrl },
    stdio: ["ignore", "pipe", "pipe"],
  });
  agent = child;
  createInterface({ input: child.stdout }).on("line", (line) => {
    console.log(`[agent] ${line}`);
    // A window closed by hand stays closed over the next rebuild; one that goes with its agent comes back.
    if (agent !== child) return;
    if (line.endsWith("  Window opened")) windowOpen = true;
    if (line.endsWith("  Window closed")) windowOpen = false;
  });
  createInterface({ input: child.stderr }).on("line", (line) => console.error(`[agent] ${line}`));
  child.on("exit", (code) => {
    if (agent !== child) return;
    agent = null;
    log(`The agent exited with code ${code}; save a C# file to start it again.`);
  });
}

/** "app" for this project's page, "other" for anything else that answers, or null. */
async function probePage() {
  try {
    const response = await fetch(pageUrl, { signal: AbortSignal.timeout(5000) });
    return (await response.text()).includes("<title>ezPz</title>") && response.ok ? "app" : "other";
  } catch {
    return null;
  }
}

async function servePage() {
  const found = await probePage();
  if (found === "app") {
    log(`Using the dev server already at ${pageUrl}`);
    return;
  }
  if (found === "other") throw new Error(`Something else is using ${pageUrl}`);

  // Nuxt itself rather than through pnpm, so ending it doesn't go through a shell.
  const nuxt = join(desktop, "node_modules", "nuxt", "bin", "nuxt.mjs");
  server = spawn(process.execPath, [nuxt, "dev", "--host", "127.0.0.1", "--port", "3000"], {
    cwd: desktop,
    stdio: ["ignore", "inherit", "inherit"],
  });
  server.on("exit", () => {
    server = null;
    if (!ending.signal.aborted) log("The dev server exited.");
    ending.abort();
  });
  const deadline = Date.now() + 120_000;
  while (!ending.signal.aborted && (await probePage()) !== "app") {
    if (Date.now() > deadline) throw new Error("The dev server didn't come up");
    await sleep(300);
  }
}

function watchAgent() {
  let changed = false;
  let wake = null;
  const watcher = watch(agentRoot, { recursive: true }, (_, file) => {
    const path = file?.replaceAll("\\", "/") ?? "";
    if (!/\.(cs|csproj|props|targets)$/.test(path)) return;
    if (/(^|\/)(bin|obj)\//.test(path) || /^EzPz\.(Tests|Cli|Command)\//.test(path)) return;
    changed = true;
    wake?.();
  });
  return {
    close: () => watcher.close(),
    /** Resolves once sources have changed and then settled, or the session is ending. */
    async next() {
      if (!changed) await Promise.race([new Promise((done) => (wake = done)), ended]);
      while (changed && !ending.signal.aborted) {
        changed = false;
        await sleep(250);
      }
    },
  };
}

async function main(changes) {
  // Only a dev build can be in the way of the build; the installed agent keeps the mouse until there's one to replace it.
  await takeOver(runningAgents().filter(isDevBuild));
  const [built] = await Promise.all([buildAgent(), servePage()]);
  if (ending.signal.aborted) return;
  if (!built) throw new Error("The agent didn't build");

  const running = runningAgents();
  production = running.find((path) => !isDevBuild(path)) ?? null;
  await takeOver(running);
  if (production) log(`Took over from ${production}`);
  startDevAgent();

  while (!ending.signal.aborted) {
    await changes.next();
    if (ending.signal.aborted) return;
    log("Rebuilding the agent");
    if (!(await buildAgent())) {
      if (!ending.signal.aborted) log("Didn't build; the last good agent keeps running.");
      continue;
    }
    if (ending.signal.aborted) return;
    await stopDevAgent();
    startDevAgent();
    log("Agent replaced");
  }
}

if (process.platform !== "win32") {
  console.error("win:dev is for Windows only.");
  process.exit(1);
}

// SIGHUP is the terminal closing, which leaves a few seconds to hand the mouse back.
for (const signal of ["SIGINT", "SIGTERM", "SIGHUP", "SIGBREAK"])
  process.on(signal, () => ending.abort());

let exitCode = 0;
const changes = watchAgent();
try {
  await main(changes);
} catch (error) {
  console.error(`[win:dev] ${error.message}`);
  exitCode = 1;
} finally {
  ending.abort();
  changes.close();
  await stopDevAgent();
  if (production) {
    spawn(production, ["--background"], {
      cwd: dirname(production),
      detached: true,
      stdio: "ignore",
    }).unref();
    log(`Started ${production} again`);
  }
  if (server) await run("taskkill", ["/PID", String(server.pid), "/T", "/F"], { stdio: "ignore" });
}
process.exit(exitCode);
