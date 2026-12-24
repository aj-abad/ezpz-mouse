import type { AgentState, ThumbWheelSettings } from "~/composables/useAgent";

export type ControlId =
  | "wheel"
  | "middle"
  | "thumbwheel"
  | "smartshift"
  | "back"
  | "forward"
  | "gesture"
  | "haptic"
  | "sensor";

export interface Point {
  x: number;
  y: number;
}

export type GroupId = "scrolling" | "buttons" | "pointer";

export const GROUPS: { id: GroupId; label: string }[] = [
  { id: "scrolling", label: "Scrolling" },
  { id: "buttons", label: "Buttons" },
  { id: "pointer", label: "Pointer" },
];

export interface Control {
  id: ControlId;
  group: GroupId;
  /** Position in the viewBox of MouseDrawing. */
  spot: Point;
}

/** The viewBox of MouseDrawing. */
export const DRAWING = { width: 390, height: 270 };

export const LIST = { padding: 6, header: 30, row: 44 };

/** In list order, top to bottom, grouped as `GROUPS`. */
export const CONTROLS: Control[] = [
  // The wheel carries two dots: turning it, and clicking it.
  { id: "wheel", group: "scrolling", spot: { x: 111, y: 112 } },
  { id: "thumbwheel", group: "scrolling", spot: { x: 254, y: 79.5 } },
  { id: "middle", group: "buttons", spot: { x: 84, y: 141 } },
  { id: "smartshift", group: "buttons", spot: { x: 174, y: 53.5 } },
  { id: "back", group: "buttons", spot: { x: 292, y: 83.5 } },
  { id: "forward", group: "buttons", spot: { x: 261.5, y: 115.5 } },
  { id: "gesture", group: "buttons", spot: { x: 229, y: 149.5 } },
  { id: "haptic", group: "buttons", spot: { x: 312, y: 146 } },
  // The underside sensor is represented on the palm rest.
  { id: "sensor", group: "pointer", spot: { x: 223, y: 44 } },
];

/** Where each group's heading and each control's row sit in the list, for the controls this mouse has. */
export function layoutList(present: readonly Control[]) {
  const headers: { id: GroupId; label: string; top: number }[] = [];
  const rows = new Map<ControlId, { top: number; first: boolean }>();
  let y = LIST.padding;
  for (const group of GROUPS) {
    const members = present.filter((control) => control.group === group.id);
    if (!members.length) continue;
    headers.push({ ...group, top: y });
    y += LIST.header;
    members.forEach((control, i) => {
      rows.set(control.id, { top: y, first: i === 0 });
      y += LIST.row;
    });
  }
  return { headers, rows, height: y + LIST.padding };
}

export const isDefaultThumbWheel = (wheel: ThumbWheelSettings | undefined) =>
  !wheel || (wheel.mode === "scroll" && wheel.speed === 100 && !wheel.inverted);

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
