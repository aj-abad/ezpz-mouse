import type { AgentState } from "~/composables/useAgent";

const IS_MAC = navigator.userAgent.includes("Mac");

/** "SharpStateChange" as "Sharp state change". */
export const waveformLabel = (name: string) =>
  name
    .replace(/(?<=[a-z])(?=[A-Z])/g, " ")
    .replace(/ (\w)/g, (_, c: string) => ` ${c.toLowerCase()}`);

export const MAX_EVENT_ID = 80;

export const sameEventId = (a: string, b: string) => a.toLowerCase() === b.toLowerCase();

/** Why an event can't have this ID, or null. `current` is the ID it has now. The agent refuses the same ones. */
export function eventIdProblem(id: string, taken: string[], current?: string): string | null {
  if (!id) return "Enter an event ID";
  if (id.length > MAX_EVENT_ID) return `Use at most ${MAX_EVENT_ID} characters`;
  if (/\s/.test(id)) return "Use a dash or dot instead of spaces";
  if (!/^[a-z0-9]/i.test(id)) return "Start with a letter or digit";
  if (!/^[a-z0-9._:-]+$/i.test(id)) return "Use only letters, digits, and . - _ :";
  if (taken.some((other) => sameEventId(other, id) && !(current && sameEventId(other, current))))
    return `“${id}” is already used by another event`;
  return null;
}

/** The program and arguments that send an event. */
function invocation(command: AgentState["command"], id: string) {
  return command.onPath
    ? { program: "ezpz", args: ["event", id] }
    : { program: command.executable ?? "ezPz.exe", args: ["--event", id] };
}

/** What to type in a terminal to send an event. */
export function eventCommand(command: AgentState["command"], id: string) {
  const { program, args } = invocation(command, id);
  // Forward slashes, as Git Bash drops unquoted backslashes and PowerShell takes either.
  let typed = IS_MAC ? program : program.replaceAll("\\", "/");
  if (!/^[\w.:/\\-]+$/.test(typed))
    // PowerShell takes a quoted path as text unless it follows &.
    typed = IS_MAC ? `'${typed.replaceAll("'", "'\\''")}'` : `& '${typed.replaceAll("'", "''")}'`;
  return [typed, ...args].join(" ");
}

/** A hook for Claude Code's settings.json. In the background, so Claude never waits for the mouse. */
export function claudeCodeHook(command: AgentState["command"], id: string) {
  const { program, args } = invocation(command, id);
  return JSON.stringify({ type: "command", command: program, args, async: true }, null, 2);
}
