<template>
  <!-- Placed against the layout's workspace rather than its scroller, so it reaches under the links and scrolls alone. -->
  <ProfilesList class="absolute inset-y-0 left-0 w-62" />

  <div class="flex h-full pl-50">
    <div class="grow relative min-w-0 px-6 flex flex-col">
      <ProfilesBreadcrumb class="shrink-0" />
      <div class="flex min-h-0 grow items-center justify-center">
        <ControlMap
          :items="items"
          :selected="selected?.control.id ?? null"
          :hovered="hoveredId"
          :pulse="pulse"
          :menu="(id) => menuFor(items.find((item) => item.control.id === id)!)"
          @select="(id) => (selectedId = id)"
          @hover="(id) => (hoveredId = id)" />
      </div>
    </div>

    <!-- Scrolls by itself, so the drawing stays in view beside whichever control is being set. -->
    <div class="flat-fields ml-auto flex min-h-0 w-72 shrink-0 flex-col">
      <UiScrollArea
        v-if="!panel"
        key="list"
        overlay
        class="min-h-0 flex-1"
        content-class="flex flex-col gap-3">
        <ul v-for="group in groups" :key="group.id" :aria-label="group.label">
          <li v-if="group.id === 'scrolling' && device">
            <ControlRow
              :label="POINT_SCROLL"
              :summary="`${view.profile.value?.pointScroll.dpi ?? device.dpi.current} DPI`"
              @click="selectedId = 'pointscroll'" />
          </li>
          <li v-for="item in group.items" :key="item.control.id">
            <UiContextMenu :items="menuFor(item)">
              <ControlRow
                :label="item.label"
                :summary="item.summary"
                :customized="item.customized"
                :shared="item.shared"
                :highlighted="hoveredId === item.control.id"
                :pulse="pulse?.id === item.control.id ? pulse.n : undefined"
                @click="selectedId = item.control.id"
                @pointerenter="hoveredId = item.control.id"
                @pointerleave="hoveredId = null" />
            </UiContextMenu>
          </li>
        </ul>
      </UiScrollArea>
      <section
        v-else
        :key="panel.id"
        :aria-label="panel.label"
        class="flex min-h-0 flex-1 flex-col">
        <!-- Every control's settings share this frame: the way back, what it is, a way back to the default, and its
             settings. -->
        <UiContextMenu :items="selected ? menuFor(selected) : []">
          <!-- As tall as a row of the list, so opening one doesn't shift the column. -->
          <header class="flex h-10 shrink-0 items-center gap-1.5 p-1">
            <UiTooltip text="All controls">
              <button
                type="button"
                aria-label="All controls"
                class="grid size-8 shrink-0 place-items-center rounded-sm bg-canvas text-ink-2 hover:bg-fill hover:text-ink"
                @click="selectedId = null">
                <IconArrowLeft class="size-4.5" />
              </button>
            </UiTooltip>
            <UiTooltip :text="DESCRIPTIONS[panel.id]">
              <h2 tabindex="0" class="min-w-0 truncate rounded-sm px-1 text-sm font-medium">
                {{ panel.label }}
              </h2>
            </UiTooltip>
            <template v-if="selected?.customized">
              <span class="size-1.5 shrink-0 rounded-full bg-accent" />
              <span class="sr-only">, changed</span>
              <UiTooltip text="Reset to default">
                <button
                  type="button"
                  aria-label="Reset to default"
                  class="ml-auto grid size-8 shrink-0 place-items-center rounded-lg text-ink-3 hover:bg-fill hover:text-ink"
                  @click="reset(selected)">
                  <IconArrowCounterClockwise class="size-4.5" />
                </button>
              </UiTooltip>
            </template>
          </header>
        </UiContextMenu>
        <ButtonEditor
          v-if="device && selected?.button && selected.control.id !== 'thumbwheel'"
          :button="selected.button"
          :binding="bindingFor(selected.button.id)"
          :apply="apply"
          @open-presets="(id) => goTo('gestures', id)"
          @open-roses="(id) => goTo('roses', id)">
          <template v-if="selected.control.id === 'haptic'" #haptics>
            <HapticSettings :device />
          </template>
        </ButtonEditor>
        <!-- Reaches into the page's margin, which keeps the scrollbar clear of the fields. -->
        <UiScrollArea
          v-else-if="device"
          overlay
          class="-mr-3 min-h-0 flex-1"
          :viewport-attrs="{ class: 'fade-ends' }"
          content-class="flex flex-col gap-5 pt-4 pr-3 pb-6 text-sm">
          <PointScroll v-if="!selected" :device />
          <ThumbWheelSettings v-else :device />
        </UiScrollArea>
      </section>
    </div>
    <p class="absolute bottom-0 left-0 h-5 text-sm text-ink-3" aria-live="polite">
      <AnimatePresence>
        <motion.span
          v-if="flashed"
          :key="flashed.id"
          class="absolute left-0 whitespace-nowrap"
          :initial="{ opacity: 0, y: 4 }"
          :animate="{ opacity: 1, y: 0 }"
          :exit="{ opacity: 0, transition: EXIT }"
          :transition="FAST">
          <span class="font-medium text-ink">{{ flashed.name }}</span> · {{ flashed.label }}
        </motion.span>
      </AnimatePresence>
    </p>
  </div>
</template>

<script setup lang="ts">
import { useTimeoutFn } from "@vueuse/core";
import { AnimatePresence, motion } from "motion-v";

import type { ButtonBinding, ButtonState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { BUTTON_LABELS } from "~/composables/useGesturePresets";
import { usePage } from "~/composables/usePage";
import { useProfileView } from "~/composables/useProfileView";
import { describeRoseItem, roseLevel, useRoseMenus } from "~/composables/useRoseMenus";
import { rememberUndo } from "~/composables/useUndo";
import { describeAction, MOUSE_BUTTONS, NOTHING } from "~/utils/actions";
import { describeBinding } from "~/utils/bindings";
import type { ControlId, PanelId } from "~/utils/controlMap";
import { CONTROLS, GROUPS, isDefaultThumbWheel } from "~/utils/controlMap";
import { IconArrowCounterClockwise, IconArrowLeft, IconSlidersHorizontal } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { EXIT, FAST } from "~/utils/motion";

definePageMeta({
  title: "Profiles",
});

const { state, device, pipeConnected, lastGesture, lastClick, lastRose, lastPress, attempt } =
  useAgent();

const view = useProfileView();
const { bindings } = view;
const bindingFor = (button: string) => bindings.value.find((b) => b.button === button);

const hoveredId = ref<ControlId | null>(null);
const { openControl: selectedId, goTo } = usePage();

const LABELS: Partial<Record<ControlId, string>> = BUTTON_LABELS;
const roses = useRoseMenus();

/** What the base profile does with a button, which an `inherit` binding runs. */
function inheritedBinding(button: string) {
  const base = state.value?.profiles.find((p) => p.id === state.value?.baseProfile);
  return base?.bindings.find((b) => b.button === button);
}

// The controls this mouse has; a button it doesn't have has no row.
const items = computed(() => {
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
  () => items.value.find((item) => item.control.id === selectedId.value) ?? null,
);

const POINT_SCROLL = "Point and scroll";
/** What's open in the column, or null for the list. */
const panel = computed<{ id: PanelId; label: string } | null>(() => {
  if (selected.value) return { id: selected.value.control.id, label: selected.value.label };
  return selectedId.value === "pointscroll" ? { id: "pointscroll", label: POINT_SCROLL } : null;
});

// A clicked row is removed without a pointerleave, which would leave its popover open.
watch(selectedId, () => (hoveredId.value = null));

// Each says what the control is; what it does by default is said by its settings.
const DESCRIPTIONS: Record<PanelId, string> = {
  pointscroll: "How fast the pointer moves, and how the wheels turn.",
  thumbwheel: "The wheel under your thumb. It scrolls sideways, or runs an action each notch.",
  middle: "Pressing the scroll wheel straight down.",
  smartshift:
    "The button behind the wheel. By default it switches the wheel between clicking and free spin.",
  back: "The rear thumb button.",
  forward: "The front thumb button.",
  gesture: "The button in the thumb rest.",
  haptic: "The panel under your thumb. It clicks with a haptic tap rather than a switch.",
};

function thumbWheelSummary() {
  const wheel = view.thumbWheel.value!;
  const extras = `${wheel.inverted ? ", inverted" : ""}${wheel.haptics ? ", haptics" : ""}`;
  if (wheel.mode === "actions")
    return `${describeAction(wheel.left ?? NOTHING)} / ${describeAction(wheel.right ?? NOTHING)}${extras}`;
  return wheel.speed === 100
    ? `Scroll sideways${extras}`
    : `Scroll sideways ${wheel.speed}%${extras}`;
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

// Escape closes the panel, unless it's closing a menu or popover first; those are still in the page when it arrives.
function onKey(event: KeyboardEvent) {
  if (event.defaultPrevented || event.key !== "Escape" || !selectedId.value) return;
  if (!document.querySelector("[data-dismissable-layer]")) selectedId.value = null;
}
onMounted(() => window.addEventListener("keydown", onKey));
onBeforeUnmount(() => window.removeEventListener("keydown", onKey));

// The mouse's own back button closes the panel, and forward opens the last one closed again.
const closed = useState<PanelId | null>("closedControl", () => null);
watch(selectedId, (now, before) => {
  if (!now && before) closed.value = before;
});
const MOUSE_BACK = 3;
const MOUSE_FORWARD = 4;
function onMouseButton(event: MouseEvent) {
  if (event.button !== MOUSE_BACK && event.button !== MOUSE_FORWARD) return;
  // Otherwise the webview takes them as history and leaves the page.
  event.preventDefault();
  if (event.type !== "mouseup") return;
  if (event.button === MOUSE_BACK) selectedId.value = null;
  else if (!selectedId.value && closed.value) selectedId.value = closed.value;
}
onMounted(() => {
  window.addEventListener("mousedown", onMouseButton);
  window.addEventListener("mouseup", onMouseButton);
});
onBeforeUnmount(() => {
  window.removeEventListener("mousedown", onMouseButton);
  window.removeEventListener("mouseup", onMouseButton);
});

// Pressing a control on the mouse lights up its dot and row, for the controls the agent can hear.
const pulse = ref<{ id: ControlId; n: number } | null>(null);
watch(lastPress, (press) => {
  const control = CONTROLS.find((c) => c.id === press?.button);
  if (control) pulse.value = { id: control.id, n: (pulse.value?.n ?? 0) + 1 };
});

// Names the gesture that just fired, for a moment.
const DIRECTION_LABELS: Record<string, string> = {
  up: "↑ Up",
  down: "↓ Down",
  left: "← Left",
  right: "→ Right",
};
const CLICK_LABELS: Record<number, string> = { 1: "Click", 2: "Double click", 3: "Triple click" };
const flashed = ref<{ id: number; name: string; label: string } | null>(null);
let flashes = 0;
const { start: clearFlash } = useTimeoutFn(() => (flashed.value = null), 1500, {
  immediate: false,
});
function flash(buttonId: string | null, label: string) {
  const button = device.value?.buttons.find((b) => b.id === buttonId);
  if (!button) return;
  flashed.value = { id: ++flashes, name: button.name, label };
  clearFlash();
}
watch(
  lastGesture,
  (gesture) => gesture && flash(gesture.button, DIRECTION_LABELS[gesture.direction]!),
);
// Names the rose option that just ran, in the folder it's in.
watch(lastRose, (event) => {
  if (!event?.ran || event.option === null) return;
  const binding = bindingFor(event.button ?? "");
  const options = binding?.mode === "rose" ? roses.find(binding.menu)?.items : undefined;
  const item = options && roseLevel(options, event.path)?.[event.option];
  flash(event.button, item ? describeRoseItem(item) : `Option ${event.option + 1}`);
});
// A plain button's single click is just a press, which would flash on every use.
watch(lastClick, (click) => {
  if (!click || (click.count === 1 && bindingFor(click.button ?? "")?.mode !== "gesture")) return;
  flash(click.button, CLICK_LABELS[click.count] ?? `${click.count} clicks`);
});

type Item = (typeof items.value)[number];

/** Puts a control back to its default; Ctrl+Z puts back what it was. */
function reset(item: Item) {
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

function menuFor(item: Item): MenuEntry[] {
  const open = item.control.id === selectedId.value;
  return [
    open
      ? {
          label: "All controls",
          icon: IconArrowLeft,
          select: () => (selectedId.value = null),
        }
      : {
          label: "Open settings",
          icon: IconSlidersHorizontal,
          select: () => (selectedId.value = item.control.id),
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
async function apply(binding: ButtonBinding | null, item: Item = selected.value!) {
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
</script>
