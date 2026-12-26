import type { ButtonAction, ClickTrigger, Direction, GesturePreset } from "~/composables/useAgent";
import { hasAction, openComplete } from "~/utils/actions";

export const DIRECTIONS: Direction[] = ["up", "down", "left", "right"];
export const GLYPHS: Record<Direction, string> = { up: "↑", down: "↓", left: "←", right: "→" };
export const DIRECTION_LABELS: Record<Direction, string> = {
  up: "Up",
  down: "Down",
  left: "Left",
  right: "Right",
};

/** What a preset has actions for. */
export type PresetTrigger = ClickTrigger | Direction;
export const CLICKS: ClickTrigger[] = ["click", "doubleClick", "tripleClick"];
export const isClick = (trigger: PresetTrigger): trigger is ClickTrigger =>
  (CLICKS as PresetTrigger[]).includes(trigger);
export const TRIGGER_LABELS: Record<PresetTrigger, string> = {
  click: "Click",
  doubleClick: "Double click",
  tripleClick: "Triple click",
  ...DIRECTION_LABELS,
};

/** "2 clicks · 4 moves": the clicks and directions that do something. */
export function countsText(preset: GesturePreset) {
  const count = (triggers: PresetTrigger[], noun: string) => {
    const n = triggers.filter((t) => hasAction(preset[t])).length;
    return n ? `${n} ${noun}${n === 1 ? "" : "s"}` : null;
  };
  return (
    [count(CLICKS, "click"), count(DIRECTIONS, "move")].filter(Boolean).join(" · ") || "No actions"
  );
}

/** Whether the agent would take the action: keys need a combination, opening needs a target, a Shortcut a choice. */
export const complete = (action: ButtonAction) => {
  if (action.type === "press" || action.type === "hold") return !!action.keys?.length;
  if (action.type === "open") return openComplete(action.open);
  if (action.type === "appleShortcut") return !!action.shortcut;
  return true;
};

// The agent sends back nulls and `repeat: false` that the editors leave out, so compare without them.
export const canonical = (value: unknown) =>
  JSON.stringify(value, (_, v) =>
    v && typeof v === "object" && !Array.isArray(v)
      ? Object.fromEntries(
          Object.entries(v)
            .filter(([, x]) => x != null && x !== false)
            .sort(([a], [b]) => a.localeCompare(b)),
        )
      : v,
  );
