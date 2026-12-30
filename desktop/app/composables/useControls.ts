import type { ButtonBinding, ButtonState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { BUTTON_LABELS } from "~/composables/useGesturePresets";
import { usePage } from "~/composables/usePage";
import { useProfileView } from "~/composables/useProfileView";
import { rememberUndo } from "~/composables/useUndo";
import { describeAction, MOUSE_BUTTONS, NOTHING } from "~/utils/actions";
import { describeBinding } from "~/utils/bindings";
import type { Control, ControlId } from "~/utils/controlMap";
import { CONTROLS, GROUPS, isDefaultThumbWheel } from "~/utils/controlMap";
import { IconArrowCounterClockwise, IconArrowLeft, IconSlidersHorizontal } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";

/** A control of the connected mouse, as the profile being viewed sets it. */
export interface ControlItem {
  control: Control;
  /** Undefined for a thumb wheel, which the mouse doesn't list as a button. */
  button: ButtonState | undefined;
  label: string;
  /** What it does now. */
  summary: string;
  /** Marks a summary that names a gesture preset or a radial menu. */
  mode?: "gesture" | "rose";
  customized: boolean;
  /** Another app has it too. */
  shared: boolean;
}

/** A press on the mouse; `n` counts presses, so each one plays again. */
export interface ControlPulse {
  id: ControlId;
  n: number;
}

const LABELS: Partial<Record<ControlId, string>> = BUTTON_LABELS;

/** The mouse's controls on the Profiles page, which one is open, and changing what they do. */
export function useControls() {
  const { state, device, attempt } = useAgent();
  const view = useProfileView();
  const { openControl, hapticsOpen } = usePage();

  /** Goes up one level: from the haptic settings to their button, or from a control to the list. */
  function back() {
    if (openControl.value === "haptic" && hapticsOpen.value) hapticsOpen.value = false;
    else openControl.value = null;
  }

  const bindingFor = (button: string) => view.bindings.value.find((b) => b.button === button);

  /** What the base profile does with a button, which an `inherit` binding runs. */
  function inheritedBinding(button: string) {
    const base = state.value?.profiles.find((p) => p.id === state.value?.baseProfile);
    return base?.bindings.find((b) => b.button === button);
  }

  // The controls this mouse has; a button it doesn't have has no row.
  const items = computed<ControlItem[]>(() => {
    const mouse = device.value;
    if (!mouse) return [];
    return CONTROLS.flatMap((control) => {
      const button = mouse.buttons.find((b) => b.id === control.id);
      if (control.id === "thumbwheel") {
        if (!mouse.thumbWheel) return [];
        const customized = !isDefaultThumbWheel(view.thumbWheel.value ?? undefined);
        return [
          {
            control,
            button,
            label: "Thumb wheel",
            summary: thumbWheelSummary(),
            customized,
            shared: mouse.thumbWheel.divertedElsewhere && !customized,
          },
        ];
      }
      if (!button) return [];
      const label = LABELS[control.id] ?? `${button.name} button`;
      const customized = !!bindingFor(button.id);
      return [
        {
          control,
          button,
          label,
          summary: describe(button),
          mode: modeOf(button),
          customized,
          shared: button.divertedElsewhere && !customized,
        },
      ];
    });
  });

  const groups = computed(() =>
    GROUPS.map((group) => ({
      ...group,
      items: items.value.filter((item) => item.control.group === group.id),
    })),
  );

  const selected = computed(
    () => items.value.find((item) => item.control.id === openControl.value) ?? null,
  );

  // The open control stays remembered when a mouse without it connects, which shows the list.
  const panelOpen = computed(() => !!selected.value || openControl.value === "scrollwheel");

  function thumbWheelSummary() {
    const wheel = view.thumbWheel.value!;
    const extras = `${wheel.inverted ? ", inverted" : ""}${wheel.haptics ? ", haptics" : ""}`;
    if (wheel.mode === "actions")
      return `${describeAction(wheel.left ?? NOTHING)} / ${describeAction(wheel.right ?? NOTHING)}${extras}`;
    return wheel.speed === 100
      ? `Scroll sideways${extras}`
      : `Scroll sideways ${wheel.speed}%${extras}`;
  }

  function modeOf(button: ButtonState) {
    const own = bindingFor(button.id);
    const mode = (own?.mode === "inherit" ? inheritedBinding(button.id) : own)?.mode;
    return mode === "gesture" || mode === "rose" ? mode : undefined;
  }

  function describe(button: ButtonState) {
    const binding = bindingFor(button.id);
    if (binding?.mode === "inherit") {
      const followed = inheritedBinding(button.id);
      return `${describeBinding(binding)} · ${followed ? describeBinding(followed) : (MOUSE_BUTTONS[button.id] ?? "Default")}`;
    }
    if (binding) return describeBinding(binding);
    // Back, forward and middle are named after what they do on their own, so their defaults can say it.
    return MOUSE_BUTTONS[button.id] ?? "Default";
  }

  /** Puts a control back to its default; Ctrl+Z puts back what it was. */
  function reset(item: ControlItem) {
    if (item.button) return apply(null, item);
    const target = view.target();
    const now = view.thumbWheel.value;
    return resetWith(
      item.label,
      "setThumbWheel",
      {
        thumbWheel: { mode: "scroll", speed: 100, inverted: false, haptics: false },
        ...target,
      },
      { thumbWheel: now && { ...now }, ...target },
    );
  }

  async function resetWith(
    label: string,
    method: string,
    params: Record<string, unknown>,
    before: Record<string, unknown>,
  ) {
    if (!(await attempt(method, params, `Couldn't reset the ${label.toLowerCase()}`))) return;
    rememberUndo(
      () => attempt(method, before, `Couldn't put the ${label.toLowerCase()} back`),
      () => attempt(method, params, `Couldn't reset the ${label.toLowerCase()}`),
      "Reset control",
    );
  }

  function menuFor(item: ControlItem): MenuEntry[] {
    const open = item.control.id === openControl.value;
    return [
      open
        ? {
            label: "All controls",
            icon: IconArrowLeft,
            select: () => (openControl.value = null),
          }
        : {
            label: "Open settings",
            icon: IconSlidersHorizontal,
            select: () => (openControl.value = item.control.id),
          },
      "separator",
      {
        label: "Reset to default",
        icon: IconArrowCounterClockwise,
        disabled: !item.customized,
        select: () => reset(item),
      },
    ];
  }

  type Target = ReturnType<typeof view.target>;

  /** Sets one button's binding in a profile, or unsets it for null, keeping the others. */
  function setBinding(target: Target, button: string, binding: ButtonBinding | null) {
    const profile = state.value?.profiles.find((p) => p.id === target.profile);
    const next = (profile?.bindings ?? []).filter((b) => b.button !== button);
    if (binding) next.push(binding);
    return attempt("setBindings", { bindings: next, ...target }, "Couldn't change the button");
  }

  // Changes apply as they're made; Ctrl+Z puts back what the button did, in the profile it was changed in.
  async function apply(binding: ButtonBinding | null, item: ControlItem) {
    const { button } = item;
    const target = view.target();
    const before = bindingFor(button!.id) ?? null;
    if (!(await setBinding(target, button!.id, binding))) return false;
    rememberUndo(
      () => setBinding(target, button!.id, before),
      () => setBinding(target, button!.id, binding),
      "Edit button",
    );
    return true;
  }

  return {
    items,
    groups,
    openControl,
    hapticsOpen,
    selected,
    panelOpen,
    back,
    bindingFor,
    menuFor,
    reset,
    apply,
  };
}
