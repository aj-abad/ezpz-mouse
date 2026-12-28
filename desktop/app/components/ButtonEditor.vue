<template>
  <div class="flex min-h-0 flex-1 flex-col pt-4 text-sm">
    <UIChips
      v-model="tab"
      :options="tabs"
      :active="draft.mode"
      :label="`What ${button.name} does`"
      class="shrink-0" />

    <ActionEditor
      v-if="tab === 'action'"
      :key="button.id"
      v-bind="press"
      inline
      class="mt-4"
      :inherit-label="canInherit ? `Same as ${baseName}` : undefined"
      :inherits="draft.inherit"
      :inherit-hint="inheritText"
      @update:model-value="setClick"
      @default="setClick(null)"
      @inherit="inherit" />
    <!-- Reaches into the page's margin, which keeps the scrollbar clear of the fields. -->
    <UIScrollArea
      v-else
      :key="tab"
      overlay
      class="-mr-3 min-h-0"
      :viewport-attrs="{ class: 'fade-ends' }"
      content-class="flex flex-col gap-5 pt-4 pr-3 pb-6">
      <slot v-if="tab === HAPTICS" name="haptics" />
      <template v-else>
        <section v-if="roseMode" class="flex flex-col gap-3" :aria-label="`${button.name} press`">
          <h3 class="text-xs font-medium text-ink-3">Quick press</h3>
          <ActionEditor
            :key="button.id"
            v-bind="press"
            :inherit-label="canInherit ? `Same as ${baseName}` : undefined"
            :allow-hold="false"
            :allow-repeat="false"
            compact
            @update:model-value="setClick"
            @default="setClick(null)"
            @inherit="inherit" />
          <p class="text-xs leading-relaxed text-ink-3">
            {{
              hasAction(draft.click ?? ownAction)
                ? "Runs on a short press that doesn't open the radial menu. Choose “Do nothing” to open the menu instantly."
                : "The radial menu opens the instant you press the button."
            }}
          </p>
        </section>

        <section
          class="flex flex-col gap-3"
          :aria-label="`${button.name} ${roseMode ? 'radial menu' : 'gestures'}`">
          <div class="flex items-center justify-between">
            <h3 class="text-xs font-medium text-ink-3">
              {{ roseMode ? "While held" : "Clicks and moves" }}
            </h3>
            <button
              type="button"
              class="text-xs text-ink-3 hover:text-ink"
              @click="roseMode ? emit('openRoses', null) : emit('openPresets', null)">
              Browse library ›
            </button>
          </div>
          <template v-if="roseMode">
            <UISelect
              v-model="menuChoice"
              :options="menuOptions"
              :label="`${button.name} radial menu`" />
            <div class="px-1">
              <p v-if="!menu" class="text-caption leading-relaxed text-ink-3">
                Hold this button to open a ring of options around the pointer. Choose a shared
                radial menu for its options, or make a new one.
              </p>
              <template v-else>
                <ul class="flex min-w-0 flex-col gap-0.5 text-caption">
                  <li v-for="line in menuLines" :key="line.key" class="flex min-w-0 gap-2">
                    <span class="w-6 shrink-0 text-ink-3 tabular-nums">{{ line.key + 1 }}</span>
                    <span class="truncate" :class="line.dim && 'text-ink-3'">{{ line.text }}</span>
                  </li>
                </ul>
                <div class="mt-4 flex items-center gap-2">
                  <p class="min-w-0 flex-1 text-xs text-ink-3">{{ menuUsed }}</p>
                  <UIButton
                    size="sm"
                    variant="secondary"
                    class="shrink-0 rounded-full!"
                    @click="emit('openRoses', menu.id)"
                    >Edit menu ›</UIButton
                  >
                </div>
              </template>
            </div>
          </template>
          <template v-else>
            <UISelect
              v-model="presetChoice"
              :options="presetOptions"
              :label="`${button.name} gesture preset`" />
            <div class="px-1">
              <p v-if="!preset" class="text-caption leading-relaxed text-ink-3">
                Click this button up to three times, or hold it and move up, down, left or right.
                Choose a shared preset for those actions, or make a new one.
              </p>
              <template v-else>
                <div class="flex items-start gap-3">
                  <PresetCompass :preset="preset" :highlight="firedDirection" class="shrink-0" />
                  <ul class="flex min-w-0 flex-col gap-0.5 text-caption">
                    <li
                      v-for="line in presetLines"
                      :key="line.key"
                      class="flex min-w-0 gap-2 transition-colors"
                      :class="fired === line.key && 'text-accent'">
                      <span class="w-5 shrink-0 text-ink-3">{{ line.glyph }}</span><span
                        class="truncate"
                        >{{ line.action }}</span
                      >
                    </li>
                  </ul>
                </div>
                <div class="mt-4 flex items-center gap-2">
                  <p class="min-w-0 flex-1 text-xs text-ink-3">{{ presetUsed }}</p>
                  <UIButton
                    size="sm"
                    variant="secondary"
                    class="shrink-0 rounded-full!"
                    @click="emit('openPresets', preset.id)"
                    >Edit preset ›</UIButton
                  >
                </div>
              </template>
            </div>
          </template>
        </section>
      </template>
    </UIScrollArea>
    <!-- Always in the page, since a status that arrives with its text isn't read out. -->
    <p
      class="shrink-0 text-xs leading-relaxed"
      :class="unfinished ? 'text-warn' : 'text-ink-3'"
      role="status">
      {{ unfinished ?? downgraded }}
    </p>
  </div>
</template>
<script setup lang="ts">
import { useTimeoutFn } from "@vueuse/core";

import type { ButtonAction, ButtonBinding, ButtonState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useGesturePresets } from "~/composables/useGesturePresets";
import { useProfileView } from "~/composables/useProfileView";
import { describeRoseItem, useRoseMenus } from "~/composables/useRoseMenus";
import { chordLabel, describeAction, hasAction, MOUSE_BUTTONS, NOTHING } from "~/utils/actions";
import { describeBinding } from "~/utils/bindings";
import type { PresetTrigger } from "~/utils/gestures";
import { canonical, CLICKS, complete, DIRECTIONS, GLYPHS, isClick } from "~/utils/gestures";

const { button, binding, apply } = defineProps<{
  button: ButtonState;
  binding: ButtonBinding | undefined;
  /** Sends the binding, null for the default; resolves false if the agent refused it. */
  apply: (binding: ButtonBinding | null) => Promise<boolean>;
}>();
const slots = defineSlots<{
  /** Settings of the button itself rather than what it does, under a chip of their own. */
  haptics?: () => unknown;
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
  /** What a press runs, or a quick press with a radial menu; null for the button's default. */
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
/** Explains when a radial menu changed a key into a shortcut, or stopped repetition. */
const downgraded = ref("");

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
  const does = own ? describeBinding(own) : (MOUSE_BUTTONS[button.id] ?? "what it does on its own");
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
  downgraded.value = "";
}

// Every state the agent pushes, a battery update included, brings new binding objects, so only a
// different button or a binding that really changed throws away an unsaved draft.
watch(() => `${button.id}|${canonical(binding ?? null)}`, reset, { immediate: true });

function setClick(action: ButtonAction | null) {
  draft.value.click = action;
  draft.value.inherit = false;
  downgraded.value = "";
}

/** Follows the base profile from now on: everything the button had of its own goes, and Ctrl+Z brings it back. */
function inherit() {
  draft.value = { ...EMPTY, inherit: true };
  downgraded.value = "";
}

/** The action as one that runs when the button comes up, which can't keep keys down or repeat. */
function onRelease(action: ButtonAction): ButtonAction {
  if (action.type === "hold") return { ...action, type: "press", repeat: false };
  return action.repeat ? { ...action, repeat: false } : action;
}

const MODES = [
  { value: "action", label: "Action" },
  { value: "gesture", label: "Gestures" },
  { value: "rose", label: "Radial" },
];
/** Switching keeps the press's action, taken from the preset when leaving one. */
const mode = computed({
  get: () => draft.value.mode,
  set: (value) => {
    if (value === draft.value.mode) return;
    const click = preset.value?.click ?? draft.value.click;
    draft.value = {
      ...EMPTY,
      mode: value as Mode,
      click: value === "rose" && click ? onRelease(click) : click,
    };
    downgraded.value = value === "rose" && click ? downgradeText(click) : "";
  },
});

const HAPTICS = "haptics";
const tabs = computed(() =>
  slots.haptics ? [...MODES, { value: HAPTICS, label: "Haptics" }] : MODES,
);
const showHaptics = ref(false);
/** The open chip: a mode, which the button then has, or haptics, which only shows its settings. */
const tab = computed({
  get: () => (showHaptics.value ? HAPTICS : mode.value),
  set: (value) => {
    showHaptics.value = value === HAPTICS;
    if (value !== HAPTICS) mode.value = value as Mode;
  },
});

/** What both ways of choosing the press's action share. */
const press = computed(() => ({
  modelValue: draft.value.inherit ? null : draft.value.click,
  label: `${button.name} press`,
  defaultLabel: defaultLabel.value,
  defaultAction: ownAction.value,
  profiles: true,
}));

// Said where it lands; Ctrl+Z puts the press back once it has applied.
function downgradeText(click: ButtonAction) {
  const why = "Since the quick press now runs when you let go";
  if (click.type === "hold")
    return `${why}, this became a keyboard shortcut that taps ${chordLabel(click.keys)} once.`;
  return click.repeat ? `${why}, it no longer repeats.` : "";
}

const menuOptions = computed(() => [
  ...(draft.value.menu ? [] : [{ value: "none", label: "Choose a radial menu" }]),
  ...roses.menus.value.map((m) => ({ value: m.id, label: m.name })),
  { value: "new", label: "New radial menu…" },
]);
const menuChoice = computed({
  get: () => draft.value.menu ?? "none",
  set: (value) => {
    if (value === "new") return void newMenu();
    if (value !== "none") draft.value.menu = value;
  },
});

/** A blank menu this button shows straight away, opened to fill in. */
async function newMenu() {
  const id = await roses.create(roses.blank());
  if (!id) return;
  draft.value.menu = id;
  emit("openRoses", id);
}

const menuLines = computed(() =>
  (menu.value?.items ?? []).map((item, key) => ({
    key,
    text: `${describeRoseItem(item)}${item.items ? " ›" : ""}`,
    dim: !item.items && item.action.type === "none",
  })),
);
const menuUsed = computed(() => {
  if (!menu.value) return "";
  const others = roses.usedBy(menu.value.id, {
    profile: view.profile.value?.id ?? "",
    button: button.id,
  });
  if (!others.length) return "Only this button shows it.";
  return `Shared with ${others.join(", ")}. Editing it changes ${others.length === 1 ? "both" : "all of them"}.`;
});

const presetOptions = computed(() => [
  ...(preset.value ? [] : [{ value: "none", label: "Choose a gesture preset" }]),
  ...presets.presets.value.map((p) => ({ value: p.id, label: p.name })),
  { value: "new", label: "New preset…" },
]);
const presetChoice = computed({
  get: () => preset.value?.id ?? "none",
  set: (value) => {
    if (value === "new") return void newPreset();
    if (value !== "none") draft.value.preset = value;
  },
});

/** A preset with just the press this button had, which it follows straight away, opened to fill in. */
async function newPreset() {
  const { click } = draft.value;
  const id = await presets.create({
    ...presets.blank(),
    click: click && complete(click) ? onRelease(click) : null,
  });
  if (!id) return;
  draft.value.preset = id;
  emit("openPresets", id);
}

const CLICK_GLYPHS = { click: "1×", doubleClick: "2×", tripleClick: "3×" };
const presetLines = computed(() => {
  const p = preset.value;
  if (!p) return [];
  return [...CLICKS, ...DIRECTIONS].flatMap((key) => {
    const action = key === "click" ? (p.click ?? OWN_ACTIONS[button.id]) : p[key];
    const glyph = isClick(key) ? CLICK_GLYPHS[key] : GLYPHS[key];
    return hasAction(action) ? [{ key, glyph, action: describeAction(action) }] : [];
  });
});
const presetUsed = computed(() => {
  if (!preset.value) return "";
  const others = presets.usedBy(preset.value.id, {
    profile: view.profile.value?.id ?? "",
    button: button.id,
  });
  if (!others.length) return "Only this button uses it.";
  return `Shared with ${others.join(", ")}. Editing it changes ${others.length === 1 ? "both" : "all of them"}.`;
});

const next = computed<ButtonBinding | null>(() => {
  const { mode, click, preset, menu, inherit } = draft.value;
  if (inherit) return { button: button.id, mode: "inherit" };
  if (mode === "rose") return { button: button.id, mode, action: click ?? ownAction.value, menu };
  if (mode === "gesture") return { button: button.id, mode, preset };
  return click && { button: button.id, mode, action: click };
});

/** What's still to be chosen before the agent would take it. */
const unfinished = computed(() => {
  const { mode, click, preset, menu, inherit } = draft.value;
  if (inherit) return undefined;
  if (mode === "gesture")
    return preset ? undefined : "Choose a gesture preset to save this button.";
  if (click && !complete(click)) return "Choose an action to save this button.";
  return mode === "rose" && !menu ? "Choose a radial menu to save this button." : undefined;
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
const firedDirection = computed(() => (fired.value && !isClick(fired.value) ? fired.value : null));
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
