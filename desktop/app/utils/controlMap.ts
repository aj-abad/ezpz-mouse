import type { AgentState, ThumbWheelSettings } from "~/composables/useAgent";

export type ControlId =
  "middle" | "thumbwheel" | "smartshift" | "back" | "forward" | "gesture" | "haptic";

/** What the column beside the drawing can open: a control, or the pointer and wheel settings. */
export type PanelId = ControlId | "pointscroll";

export const POINT_SCROLL_LABEL = "Point and scroll";

export interface Point {
  x: number;
  y: number;
}

export type GroupId = "scrolling" | "buttons";

export const GROUPS: { id: GroupId; label: string }[] = [
  { id: "scrolling", label: "Scrolling" },
  { id: "buttons", label: "Buttons" },
];

export interface Control {
  id: ControlId;
  group: GroupId;
  /** Position in the viewBox of MouseDrawing. */
  spot: Point;
}

/** The viewBox of MouseDrawing. */
export const DRAWING = { width: 390, height: 270 };

/** In list order, top to bottom, grouped as `GROUPS`. */
export const CONTROLS: Control[] = [
  { id: "thumbwheel", group: "scrolling", spot: { x: 254, y: 79.5 } },
  { id: "middle", group: "buttons", spot: { x: 102, y: 128 } },
  { id: "smartshift", group: "buttons", spot: { x: 174, y: 53.5 } },
  { id: "back", group: "buttons", spot: { x: 292, y: 83.5 } },
  { id: "forward", group: "buttons", spot: { x: 261.5, y: 115.5 } },
  { id: "gesture", group: "buttons", spot: { x: 229, y: 149.5 } },
  { id: "haptic", group: "buttons", spot: { x: 312, y: 146 } },
];

export const isDefaultThumbWheel = (wheel: ThumbWheelSettings | undefined) =>
  !wheel || (wheel.mode === "scroll" && wheel.speed === 100 && !wheel.inverted && !wheel.haptics);

/** Controls another app has diverted and ezPz leaves at their default, so the other app acts on them. */
export function sharedControlCount(state: AgentState) {
  const device = state.device;
  if (!device) return 0;
  const bound = new Set(state.bindings.map((b) => b.button));
  const buttons = device.buttons.filter((b) => b.divertedElsewhere && !bound.has(b.id)).length;
  return (
    buttons +
    (device.thumbWheel?.divertedElsewhere && isDefaultThumbWheel(state.thumbWheel) ? 1 : 0)
  );
}
