<template>
  <section aria-label="Selected action" class="flex min-w-0 flex-col gap-4">
    <div
      class="flex h-22 shrink-0 items-center gap-3 rounded-xl bg-fill/50 px-4"
      aria-label="How to do it">
      <span class="grid size-12 shrink-0 place-items-center rounded-full bg-panel ring-1 ring-line">
        <component :is="ICONS[trigger]" class="size-6 text-accent" aria-hidden="true" />
      </span>
      <div class="min-w-0 flex-1">
        <h3 class="text-sm font-semibold">
          {{ isClick(trigger) ? TRIGGER_LABELS[trigger] : `Move ${trigger}` }}
        </h3>
        <p class="mt-1 line-clamp-2 text-xs leading-4 text-ink-3">{{ guide }}</p>
      </div>
    </div>

    <div class="flex flex-col gap-2">
      <h3 class="text-xs font-medium text-ink-2">Action</h3>
      <ActionEditor
        :key="trigger"
        :model-value="preset[trigger] ?? null"
        :label="`${preset.name} ${TRIGGER_LABELS[trigger]}`"
        :default-label="defaultLabel"
        :allow-hold="!isClick(trigger)"
        :allow-repeat="!isClick(trigger)"
        repeat-label="Repeat with movement"
        profiles
        @update:model-value="(action) => emit('change', trigger, action)"
        @default="emit('change', trigger, null)" />
      <UiScrollArea
        class="h-20 rounded-lg bg-fill/50 text-xs leading-relaxed text-ink-3"
        content-class="px-3 py-2"
        aria-label="Behavior">
        <p class="mb-1 font-medium text-ink-2">{{ behavior.title }}</p>
        <p>{{ behavior.text }}</p>
      </UiScrollArea>
    </div>
    <div v-if="isClick(trigger) && hasAction(preset.doubleClick)" class="flex flex-col gap-2">
      <UiSlider
        v-model="wait"
        label="Click wait"
        :min="150"
        :max="600"
        :step="25"
        :default-value="300"
        :format="(ms) => `${ms} ms`"
        @commit="
          (ms) => attempt('setMultiClickMs', { ms }, 'Couldn\'t change how long clicks wait')
        " />
      <p class="text-xs leading-relaxed text-ink-3">
        How long a click waits for another, in every preset. Shorter feels snappier; longer is
        easier to hit.
      </p>
    </div>
    <p v-if="!isClick(trigger)" class="text-xs leading-relaxed text-ink-3">
      For more than four actions on one button, use a radial menu: its folders can nest as deep as
      you like.
    </p>
  </section>
</template>

<script setup lang="ts">
import type { ButtonAction, GesturePreset } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { hasAction } from "~/utils/actions";
import type { PresetTrigger } from "~/utils/gestures";
import { isClick, TRIGGER_LABELS } from "~/utils/gestures";
import {
  IconArrowDown,
  IconArrowLeft,
  IconArrowRight,
  IconArrowUp,
  IconCursorClick,
} from "~/utils/icons";

const { preset, trigger } = defineProps<{ preset: GesturePreset; trigger: PresetTrigger }>();
/** A null action is the button's own for a click, and none for a double or triple click. */
const emit = defineEmits<{ change: [trigger: PresetTrigger, action: ButtonAction | null] }>();
const { state, attempt } = useAgent();
const ICONS = {
  click: IconCursorClick,
  doubleClick: IconCursorClick,
  tripleClick: IconCursorClick,
  up: IconArrowUp,
  down: IconArrowDown,
  left: IconArrowLeft,
  right: IconArrowRight,
};

const wait = ref(300);
watchEffect(() => (wait.value = state.value?.multiClickMs ?? 300));

const guide = computed(() => {
  if (trigger === "click") return "Press and let go without moving.";
  if (trigger === "doubleClick") return "Click twice quickly without moving.";
  if (trigger === "tripleClick") return "Click three times quickly without moving.";
  return `Hold the button, then move ${trigger}.`;
});
const defaultLabel = computed(() => {
  if (trigger === "click") return "What the button does on its own";
  return isClick(trigger) ? `No ${TRIGGER_LABELS[trigger].toLowerCase()}` : undefined;
});

const behavior = computed(() => {
  const action = preset[trigger];
  if (isClick(trigger)) {
    if (!action && trigger === "click")
      return {
        title: "Each button's own click",
        text: "Back, forward and middle click as usual. The other buttons do nothing on a click.",
      };
    if (!hasAction(action))
      return { title: "No action assigned", text: "Nothing runs on this click." };
    return {
      title: "Runs when you let go",
      text:
        trigger === "click" && hasAction(preset.doubleClick)
          ? "Waits a moment first, in case a second click follows."
          : "A click that turns into a movement runs the movement instead.",
    };
  }
  if (!hasAction(action))
    return { title: "No action assigned", text: "No action is assigned to this direction yet." };
  if (action.repeat)
    return {
      title: "Repeats with movement",
      text: "Runs after a 2 mm movement, then repeats every 4 mm as you keep moving.",
    };
  if (action.type === "hold")
    return {
      title: "Keyboard key",
      text: "Starts after a 2 mm movement. The key stays down, and repeats, until you release the button or change direction.",
    };
  return {
    title: "Runs as you move",
    text: "Runs as soon as you move 2 mm in this direction. You can release the button straight away.",
  };
});
</script>
