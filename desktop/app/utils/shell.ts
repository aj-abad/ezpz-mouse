/**
 * What hosts the page: the agent's own Photino window, which takes the pipe's wire format over the webview's message
 * bridge, or a plain browser, for previews.
 */
export type Shell = "photino" | null;

/** The bridge Photino puts on `window.external`. */
interface PhotinoBridge {
  sendMessage(message: string): void;
  receiveMessage(callback: (message: string) => void): void;
}

function photinoBridge(): PhotinoBridge | null {
  const external = (window as { external?: Partial<PhotinoBridge> }).external;
  return typeof external?.sendMessage === "function" &&
    typeof external.receiveMessage === "function"
    ? (external as PhotinoBridge)
    : null;
}

export const shell: Shell = photinoBridge() ? "photino" : null;

export interface AgentEvent {
  event: string;
  data: unknown;
}

const REQUEST_TIMEOUT_MS = 10_000;

const pending = new Map<
  number,
  { resolve: (value: unknown) => void; reject: (reason: unknown) => void }
>();
const eventHandlers = new Set<(event: AgentEvent) => void>();
let nextId = 0;
let photino: PhotinoBridge | null = null;

/** The bridge, listening for replies and events from the first use on. */
function bridge(): PhotinoBridge {
  if (photino) return photino;
  photino = photinoBridge()!;
  photino.receiveMessage((text) => {
    const message = JSON.parse(text) as {
      id?: number;
      result?: unknown;
      error?: string;
      event?: string;
      data?: unknown;
    };
    if (message.event === "automation.eval") {
      void runAutomation(message.data as { id: number; script: string });
      return;
    }
    if (message.event !== undefined) {
      for (const handler of eventHandlers) handler(message as AgentEvent);
      return;
    }
    const call = pending.get(message.id!);
    if (!call) return;
    pending.delete(message.id!);
    // Rejected with the message alone, which is what callers show.
    if (message.error !== undefined) call.reject(message.error);
    else call.resolve(message.result);
  });
  return photino;
}

/**
 * Runs a script a tool sent through the agent's `ui.eval`, which the agent only sends when it started with
 * automation on, and answers with what it returned as JSON. The script is the body of an async function.
 */
async function runAutomation({ id, script }: { id: number; script: string }) {
  let params: { id: number; result?: string; error?: string };
  try {
    const run = new Function(`return (async () => {\n${script}\n})();`) as () => Promise<unknown>;
    params = { id, result: JSON.stringify((await run()) ?? null) };
  } catch (error) {
    params = {
      id,
      error: error instanceof Error ? `${error.name}: ${error.message}` : String(error),
    };
  }
  bridge().sendMessage(JSON.stringify({ id: 0, method: "ui.evalResult", params }));
}

function photinoCall<T>(method: string, params: Record<string, unknown> = {}): Promise<T> {
  const id = ++nextId;
  return new Promise<T>((resolve, reject) => {
    const timer = setTimeout(() => {
      pending.delete(id);
      reject("The agent didn't answer.");
    }, REQUEST_TIMEOUT_MS);
    pending.set(id, {
      resolve: (value) => (clearTimeout(timer), resolve(value as T)),
      reject: (reason) => (clearTimeout(timer), reject(reason)),
    });
    bridge().sendMessage(JSON.stringify({ id, method, params }));
  });
}

/** Asks the agent; rejects with the agent's message when it refuses. */
export function agentCall<T>(method: string, params: Record<string, unknown> = {}): Promise<T> {
  return photinoCall<T>(method, params);
}

/** What the agent pushes: state, keys, gestures and the rest. */
export function onAgentEvent(handler: (event: AgentEvent) => void) {
  bridge();
  eventHandlers.add(handler);
}

export function startWindowDrag() {
  if (shell) void photinoCall("window.drag");
}

export type WindowEdge =
  "top" | "bottom" | "left" | "right" | "topLeft" | "topRight" | "bottomLeft" | "bottomRight";

/** Resizes the window with the mouse from a press on `edge`. Windows only; a Mac's window has its own edges. */
export function startWindowResize(edge: WindowEdge) {
  if (shell) void photinoCall("window.resize", { edge });
}

export function minimizeWindow() {
  if (shell) void photinoCall("window.minimize");
}

export function closeWindow() {
  if (shell) void photinoCall("window.close");
}
