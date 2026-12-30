import { useEventListener } from "@vueuse/core";

const isMac = navigator.userAgent.includes("Mac");

// Find, print, save, open, source, downloads, history and zoom.
const COMMAND_KEYS = new Set([
  "KeyF",
  "KeyG",
  "KeyP",
  "KeyS",
  "KeyO",
  "KeyU",
  "KeyJ",
  "KeyH",
  "Equal",
  "Minus",
  "Digit0",
  "NumpadAdd",
  "NumpadSubtract",
  "Numpad0",
]);
// Find next and caret browsing.
const FUNCTION_KEYS = new Set(["F3", "F7"]);
// Reload and the inspector, which a dev build keeps.
const DEV_COMMAND_KEYS = new Set(["KeyR"]);
const DEV_FUNCTION_KEYS = new Set(["F5", "F12"]);

function isBrowserShortcut({ code, ctrlKey, metaKey, shiftKey, altKey }: KeyboardEvent) {
  const command = isMac ? metaKey : ctrlKey;
  if (FUNCTION_KEYS.has(code) || (!import.meta.dev && DEV_FUNCTION_KEYS.has(code))) return true;
  // History navigation. On a Mac, Option with an arrow moves the caret in a field.
  if (!isMac && altKey && (code === "ArrowLeft" || code === "ArrowRight")) return true;
  // Cmd+H hides the app on a Mac.
  if (!command || (isMac && code === "KeyH")) return false;
  // AltGr reports as Ctrl+Alt, and types characters on some layouts.
  if (altKey && !isMac) return false;
  if (COMMAND_KEYS.has(code)) return true;
  if (import.meta.dev) return false;
  return DEV_COMMAND_KEYS.has(code) || (shiftKey && (code === "KeyI" || code === "KeyC"));
}

/** Stops the webview from acting as a web page: its shortcuts, its zoom and its own context menu. */
export function useBrowserControls() {
  useEventListener(
    window,
    "keydown",
    (event) => {
      if (isBrowserShortcut(event)) event.preventDefault();
    },
    { capture: true },
  );
  // Ctrl with the wheel, and a trackpad pinch, zoom the page.
  useEventListener(
    window,
    "wheel",
    (event) => {
      if (event.ctrlKey) event.preventDefault();
    },
    { passive: false },
  );
  // A dev build keeps the menu for the inspector.
  useEventListener(window, "contextmenu", (event) => {
    if (!import.meta.dev) event.preventDefault();
  });
}
