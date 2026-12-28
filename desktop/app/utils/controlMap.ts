import type { ThumbWheelSettings } from "~/composables/useAgent";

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
  /** Where the control is in the picture of MouseModel, in units of `DRAWING`. */
  spot: Point;
}

/** The viewBox of MouseDrawing, which MouseModel fills the same way. */
export const DRAWING = { width: 390, height: 270 };

/** The middle of the ring of dots on the haptic pad, as MouseModel draws it. A press ripples out from here. */
export const HAPTIC_SPOT: Point = { x: 281, y: 158.5 };

/** In list order, top to bottom, grouped as `GROUPS`. */
export const CONTROLS: Control[] = [
  { id: "thumbwheel", group: "scrolling", spot: { x: 259, y: 71 } },
  { id: "middle", group: "buttons", spot: { x: 89.5, y: 133 } },
  { id: "smartshift", group: "buttons", spot: { x: 160.5, y: 64.5 } },
  { id: "back", group: "buttons", spot: { x: 280.5, y: 86 } },
  { id: "forward", group: "buttons", spot: { x: 256, y: 114.5 } },
  { id: "gesture", group: "buttons", spot: { x: 225.5, y: 150.5 } },
  { id: "haptic", group: "buttons", spot: HAPTIC_SPOT },
];

export const isDefaultThumbWheel = (wheel: ThumbWheelSettings | undefined) =>
  !wheel || (wheel.mode === "scroll" && wheel.speed === 100 && !wheel.inverted && !wheel.haptics);
