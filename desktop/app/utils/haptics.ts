import type { AgentState } from "~/composables/useAgent";

const IS_MAC = navigator.userAgent.includes("Mac");

/** "SharpStateChange" as "Sharp state change". */
export const waveformLabel = (name: string) =>
  name
    .replace(/(?<=[a-z])(?=[A-Z])/g, " ")
    .replace(/ (\w)/g, (_, c: string) => ` ${c.toLowerCase()}`);

/**
 * How each waveform feels, step by step: 1 to 3 is a knock and a to c a buzz, weakest first, and a dot is a pause. Read
 * off the diagrams in Logitech's docs, as the mouse can't be asked. They give the order and rough strength but no
 * timing, and leave out WhisperCollision.
 * https://logitech.github.io/actions-sdk-docs/csharp/haptics/haptics-getting-started/
 */
const PATTERNS: Record<string, string> = {
  SharpStateChange: "2..1",
  DampStateChange: "1..1",
  SharpCollision: "21",
  DampCollision: "aa",
  SubtleCollision: "11",
  HappyAlert: "1.1.1.222",
  AngryAlert: "aba.1.1.1.1.1",
  Completed: "2..11",
  Square: "1.1.1..1",
  Wave: "1.1.1.abca",
  Firework: "23...1.1.1",
  Mad: "2.2.2.2",
  Knock: "1..1..1",
  Jingle: "1.111.1..bb",
  Ringing: "abc.abc....abc.abc",
};

export interface PatternStep {
  /** 0 is a pause. */
  strength: 0 | 1 | 2 | 3;
  buzz: boolean;
}

/** The steps to draw for a waveform, or null where its pattern isn't known. */
export function waveformPattern(name: string): PatternStep[] | null {
  const pattern = PATTERNS[name];
  if (!pattern) return null;
  return [...pattern].map((step) => {
    const buzz = "abc".includes(step);
    const strength = buzz ? "abc".indexOf(step) + 1 : step === "." ? 0 : Number(step);
    return { strength: strength as PatternStep["strength"], buzz };
  });
}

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
