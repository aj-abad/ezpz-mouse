import { useEventListener } from "@vueuse/core";

import { useAgent } from "~/composables/useAgent";
import type { MousePart, MouseWheel } from "~/utils/mouseModel";

/** The bits of `MouseEvent.buttons`. */
const BUTTON_BITS: [number, MousePart][] = [
  [1, "left"],
  [2, "right"],
  [4, "middle"],
  [8, "back"],
  [16, "forward"],
];

const NOTCH_PIXELS = 100;
const LINE_PIXELS = 100 / 3;
/** Notches in one turn of each wheel. */
const NOTCHES: Record<MouseWheel, number> = { main: 24, thumb: 18 };

/**
 * What the hand does on the mouse: the buttons held, and turns of the wheels in radians. The agent hears only the
 * buttons it diverts. The rest reaches the page as ordinary input, so only while the pointer is over the window.
 */
export function useMouseInput(onTurn: (wheel: MouseWheel, angle: number) => void) {
  const { state, device, heldButtons } = useAgent();

  const buttons = ref(0);
  const held = computed<ReadonlySet<MousePart>>(() => {
    const native = BUTTON_BITS.filter(([bit]) => buttons.value & bit).map(([, part]) => part);
    return new Set([...native, ...([...heldButtons.value] as MousePart[])]);
  });

  // Every pointer event says which buttons are down, so a release that went missing, as at the end of a window
  // drag, is made up for by the next move.
  const listen = { capture: true, passive: true };
  useEventListener(
    window,
    ["pointerdown", "pointermove", "pointerup", "mousedown", "mouseup"],
    (event: MouseEvent) => {
      if (event instanceof PointerEvent && event.pointerType !== "mouse") return;
      buttons.value = event.buttons;
    },
    listen,
  );
  useEventListener(window, "blur", () => (buttons.value = 0));

  useEventListener(
    window,
    "wheel",
    (event: WheelEvent) => {
      // A pinch on a trackpad arrives as a wheel with Ctrl; Shift makes the main wheel scroll sideways.
      const sideways = event.deltaX !== 0 && !event.shiftKey;
      const unit = event.deltaMode === WheelEvent.DOM_DELTA_LINE ? LINE_PIXELS : 1;
      // Natural scrolling on a Mac flips the event, not the wheel.
      const natural = (event as { webkitDirectionInvertedFromDevice?: boolean })
        .webkitDirectionInvertedFromDevice;
      const notches = (delta: number) => ((natural ? -delta : delta) * unit) / NOTCH_PIXELS;
      const turn = (wheel: MouseWheel, count: number) =>
        count && onTurn(wheel, (count / NOTCHES[wheel]) * Math.PI * 2);

      const main = event.deltaY || (sideways ? 0 : event.deltaX);
      turn("main", notches(main) * (device.value?.scrollInverted ? -1 : 1));
      if (!sideways) return;
      const wheel = state.value?.thumbWheel;
      turn(
        "thumb",
        (notches(event.deltaX) * (wheel?.inverted ? -1 : 1)) / ((wheel?.speed ?? 100) / 100),
      );
    },
    listen,
  );

  return { held };
}
