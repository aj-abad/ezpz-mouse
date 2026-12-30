<template>
  <div class="flex min-h-0 flex-1 flex-col pt-4 text-sm">
    <ActionEditor
      :key="button.id"
      :model-value="draft.inherit || draft.mode !== 'action' ? null : draft.click"
      :label="`${button.name} press`"
      :default-label="defaultLabel"
      :default-action="ownAction"
      :inherit-label="canInherit ? `Same as ${baseName}` : undefined"
      :inherits="draft.inherit"
      :inherit-hint="inheritText"
      :extras="shared"
      :extra="chosenShared"
      :extra-kind="roseMode ? 'Radial menu, while held' : 'Gestures, on clicks and moves'"
      :notice="notice"
      profiles
      inline
      @update:model-value="setClick"
      @default="setClick(null)"
      @inherit="inherit"
      @extra="chooseShared">
      <template #extra>
        <div v-if="roseMode ? menu : preset" class="flex flex-col gap-3">
          <p v-if="!lines.length" class="text-xs text-ink-3">Nothing set yet</p>
          <ul v-else class="grid grid-cols-2 gap-x-3 gap-y-0.5 text-caption">
            <li
              v-for="line in lines"
              :key="line.key"
              class="flex min-w-0 gap-2 transition-colors"
              :class="line.key === fired ? 'text-accent' : line.dim && 'text-ink-3'">
              <span class="w-5 shrink-0 text-ink-3 tabular-nums">{{ line.glyph }}</span>
              <span class="truncate" :title="line.text">{{ line.text }}</span>
            </li>
          </ul>
          <button
            type="button"
            class="flex h-9 items-center gap-3 rounded-lg bg-fill px-3 text-left text-sm hover:bg-fill-strong"
            @click="roseMode ? emit('openRoses', draft.menu) : emit('openPresets', draft.preset)">
            <span class="min-w-0 flex-1 truncate">{{
              roseMode ? "Edit menu" : "Edit preset"
            }}</span>
            <IconCaretRight class="size-4 shrink-0 text-ink-3" />
          </button>
        </div>
      </template>
    </ActionEditor>
  </div>
</template>

<script setup lang="ts">
import { useTimeoutFn } from "@vueuse/core";

import type { GroupedChoice } from "~/composables/useActionChoices";
import type { ButtonAction, ButtonBinding, ButtonState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useGesturePresets } from "~/composables/useGesturePresets";
import { useProfileView } from "~/composables/useProfileView";
import { describeRoseItem, useRoseMenus } from "~/composables/useRoseMenus";
import { describeAction, hasAction, MOUSE_BUTTONS, NOTHING, openKind } from "~/utils/actions";
import { describeBinding } from "~/utils/bindings";
import type { PresetTrigger } from "~/utils/gestures";
import { canonical, CLICKS, complete, DIRECTIONS, GLYPHS, isClick } from "~/utils/gestures";
import { IconCaretRight } from "~/utils/icons";

const { button, binding, apply } = defineProps<{
  button: ButtonState;
  binding: ButtonBinding | undefined;
  /** Sends the binding, null for the default; resolves false if the agent refused it. */
  apply: (binding: ButtonBinding | null) => Promise<boolean>;
}>();
const emit = defineEmits<{
  /** Opens the presets page, on this preset if one is given. */
  openPresets: [id: string | null];
  /** Opens the radial menus page, on this menu if one is given. */
  openRoses: [id: string | null];
}>();

/** What the button does without ezPz, as an action, for the buttons whose own action is known. */
const OWN_ACTIONS: Record<string, ButtonAction> = {
  back: { type: "click", mouse: "back" },
  forward: { type: "click", mouse: "forward" },
  middle: { type: "click", mouse: "middle" },
};
/** What a press does before it's set. */
const ownAction = computed(() => OWN_ACTIONS[button.id] ?? NOTHING);
const defaultLabel = computed(() => MOUSE_BUTTONS[button.id] ?? "What it does on its own");

type Mode = "action" | "gesture" | "rose";
interface Draft {
  mode: Mode;
  /** What a press runs; null for the button's default. */
  click: ButtonAction | null;
  /** The gesture preset followed, once one is chosen. */
  preset: string | null;
  /** The radial menu shown, once one is chosen. */
  menu: string | null;
  /** The button does whatever the base profile does with it, and nothing of its own. */
  inherit: boolean;
}
const EMPTY: Draft = { mode: "action", click: null, preset: null, menu: null, inherit: false };
const draft = ref<Draft>({ ...EMPTY });
const roseMode = computed(() => draft.value.mode === "rose");

const { state, lastGesture, lastClick } = useAgent();
const presets = useGesturePresets();
const roses = useRoseMenus();
const view = useProfileView();
const preset = computed(() => presets.find(draft.value.preset));
const menu = computed(() => roses.find(draft.value.menu));

/** The profile others follow, which can't follow anything itself. */
const baseName = computed(
  () => state.value?.profiles.find((p) => p.id === state.value?.baseProfile)?.name ?? "Default",
);
const canInherit = computed(
  () => !!state.value && view.profile.value?.id !== state.value.baseProfile,
);
const inheritText = computed(() => {
  const base = state.value?.profiles.find((p) => p.id === state.value?.baseProfile);
  const own = base?.bindings.find((b) => b.button === button.id);
  const described = own
    ? describeBinding(own)
    : (MOUSE_BUTTONS[button.id] ?? "what it does on its own");
  const does = own?.mode === "rose" ? `the ${described} radial menu` : described;
  return `Does whatever ${baseName.value} does with this button, gestures and radial menus included: ${does}.`;
});

function reset() {
  const b = binding;
  draft.value = {
    mode: b?.mode === "gesture" || b?.mode === "rose" ? b.mode : "action",
    click: b?.action ?? null,
    preset: b?.mode === "gesture" ? (b.preset ?? null) : null,
    menu: b?.mode === "rose" ? (b.menu ?? null) : null,
    inherit: b?.mode === "inherit",
  };
}

// Every state the agent pushes, a battery update included, brings new binding objects, so only a
// different button or a binding that really changed throws away an unsaved draft.
watch(() => `${button.id}|${canonical(binding ?? null)}`, reset, { immediate: true });

function setClick(action: ButtonAction | null) {
  draft.value = { ...EMPTY, click: action };
}

/** Follows the base profile from now on: everything the button had of its own goes, and Ctrl+Z brings it back. */
function inherit() {
  draft.value = { ...EMPTY, inherit: true };
}

/** The action as one that runs when the button comes up, which can't keep keys down or repeat. */
function onRelease(action: ButtonAction): ButtonAction {
  if (action.type === "hold") return { ...action, type: "press", repeat: false };
  return action.repeat ? { ...action, repeat: false } : action;
}

const GESTURE = "gesture:";
const ROSE = "rose:";
const NEW = "new";

/** The gesture presets and radial menus, listed beside the actions. */
const shared = computed<GroupedChoice[]>(() => {
  const gestures = { group: "Gestures", keywords: "gesture preset click move" };
  const menus = { group: "Radial menus", keywords: "radial menu ring hold" };
  const all: GroupedChoice[] = [
    ...presets.presets.value.map((p) => ({ ...gestures, id: GESTURE + p.id, label: p.name })),
    { ...gestures, id: GESTURE + NEW, label: "New preset…" },
    ...roses.menus.value.map((m) => ({ ...menus, id: ROSE + m.id, label: m.name })),
    { ...menus, id: ROSE + NEW, label: "New radial menu…" },
  ];
  // One that's gone can't be picked again, but the button still says it had one.
  const now = chosenShared.value;
  if (now && !all.some((choice) => choice.id === now))
    all.push(
      roseMode.value
        ? { ...menus, id: now, label: "Deleted menu" }
        : { ...gestures, id: now, label: "Deleted preset" },
    );
  return all;
});
const chosenShared = computed(() => {
  const { mode, preset, menu, inherit } = draft.value;
  if (inherit || mode === "action") return undefined;
  return mode === "rose" ? `${ROSE}${menu ?? ""}` : `${GESTURE}${preset ?? ""}`;
});

function chooseShared(id: string) {
  if (id === GESTURE + NEW) return void newPreset();
  if (id === ROSE + NEW) return void newMenu();
  draft.value = id.startsWith(ROSE)
    ? { ...EMPTY, mode: "rose", menu: id.slice(ROSE.length) }
    : { ...EMPTY, mode: "gesture", preset: id.slice(GESTURE.length) };
}

/** A blank menu this button shows straight away, opened to fill in. */
async function newMenu() {
  const id = await roses.create(roses.blank());
  if (!id) return;
  draft.value = { ...EMPTY, mode: "rose", menu: id };
  emit("openRoses", id);
}

/** A preset with just the press this button had, which it follows straight away, opened to fill in. */
async function newPreset() {
  const { click } = draft.value;
  const id = await presets.create({
    ...presets.blank(),
    click: click && complete(click) ? onRelease(click) : null,
  });
  if (!id) return;
  draft.value = { ...EMPTY, mode: "gesture", preset: id };
  emit("openPresets", id);
}

const CLICK_GLYPHS = { click: "1×", doubleClick: "2×", tripleClick: "3×" };
/** What the preset or menu does, by click and direction or by place in the ring. */
const lines = computed(() => {
  if (roseMode.value)
    return (menu.value?.items ?? []).map((item, index) => ({
      key: `${index}`,
      glyph: `${index + 1}`,
      text: `${describeRoseItem(item)}${item.items ? " ›" : ""}`,
      dim: !item.items && item.action.type === "none",
    }));
  const p = preset.value;
  if (!p) return [];
  return [...CLICKS, ...DIRECTIONS].flatMap((key) => {
    const action = key === "click" ? (p.click ?? OWN_ACTIONS[button.id]) : p[key];
    const glyph = isClick(key) ? CLICK_GLYPHS[key] : GLYPHS[key];
    return hasAction(action) ? [{ key, glyph, text: describeAction(action), dim: false }] : [];
  });
});

const next = computed<ButtonBinding | null>(() => {
  const { mode, click, preset, menu, inherit } = draft.value;
  if (inherit) return { button: button.id, mode: "inherit" };
  if (mode === "rose") return { button: button.id, mode, menu };
  if (mode === "gesture") return { button: button.id, mode, preset };
  return click && { button: button.id, mode, action: click };
});

/** What's still to be chosen before the agent would take it. */
const unfinished = computed(() => {
  const { mode, click, preset, menu, inherit } = draft.value;
  if (inherit) return undefined;
  if (mode === "gesture") return preset ? undefined : "Not saved yet. Choose a gesture preset.";
  if (mode === "rose") return menu ? undefined : "Not saved yet. Choose a radial menu.";
  return click && !complete(click) ? `Not saved yet. ${missingFrom(click)}` : undefined;
});

const missingFrom = (action: ButtonAction) => {
  if (action.type === "press" || action.type === "hold") return "Record the keys to use.";
  if (action.type !== "open") return "Choose an action.";
  return {
    app: "Choose an app.",
    url: "Enter a web address.",
    path: "Enter the path of a file or folder.",
  }[openKind(action.open)];
};

/** Shown with what's assigned. A deleted preset or menu is saved already, but does nothing. */
const notice = computed(() => {
  if (unfinished.value) return unfinished.value;
  const { mode, inherit } = draft.value;
  if (inherit || mode === "action") return undefined;
  if (mode === "rose") return menu.value ? undefined : "This menu was deleted. Choose another one.";
  return preset.value ? undefined : "This preset was deleted. Choose another one.";
});

// Changes apply as they're made, with Ctrl+Z to put them back, once the agent would take them.
// A refused change goes back to what the button does, rather than staying on screen as if it applied.
watch(
  () => canonical(next.value),
  async (now) => {
    if (!unfinished.value && now !== canonical(binding ?? null) && !(await apply(next.value)))
      reset();
  },
);

// Using the button lights up what it just ran.
const fired = ref<PresetTrigger | null>(null);
const { start: unlight } = useTimeoutFn(() => (fired.value = null), 700, { immediate: false });
function light(trigger: PresetTrigger) {
  fired.value = trigger;
  unlight();
}
watch(
  lastClick,
  (click) => click?.button === button.id && light(CLICKS[click.count - 1] ?? "click"),
);
watch(lastGesture, (gesture) => gesture?.button === button.id && light(gesture.direction));
</script>
