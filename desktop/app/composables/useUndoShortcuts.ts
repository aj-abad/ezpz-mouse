import { redoLast, undoLast } from "~/composables/useUndo";

const isMac = navigator.userAgent.includes("Mac");

/** Ctrl+Z puts back the last change, except in a field, where it undoes typing. */
export function useUndoShortcuts() {
  function onKey(event: KeyboardEvent) {
    if (event.defaultPrevented) return;
    const command = isMac ? event.metaKey : event.ctrlKey;
    if (!command || event.altKey || !["KeyZ", "KeyY"].includes(event.code)) return;
    if ((event.target as HTMLElement | null)?.closest("input, textarea, [contenteditable]")) return;
    event.preventDefault();
    void (event.shiftKey || event.code === "KeyY" ? redoLast() : undoLast());
  }
  onMounted(() => window.addEventListener("keydown", onKey));
  onBeforeUnmount(() => window.removeEventListener("keydown", onKey));
}
