<template>
  <div role="group" aria-label="Choose a click" class="grid w-full grid-cols-3 gap-2">
    <button
      v-for="click in CLICKS"
      :key="click"
      type="button"
      :disabled="click === 'tripleClick' && !hasAction(preset.doubleClick)"
      :aria-label="`Edit ${TRIGGER_LABELS[click]}: ${summary(click)}`"
      :title="summary(click)"
      :aria-pressed="selected === click"
      class="flex h-17 min-w-0 flex-col items-center justify-center gap-0.5 rounded-xl border px-1.5 py-1 text-center transition-colors disabled:opacity-40"
      :class="
        selected === click
          ? 'border-accent bg-accent/8'
          : 'border-line bg-field enabled:hover:border-ink-3'
      "
      @click="emit('select', click)">
      <span
        class="text-xxs font-semibold whitespace-nowrap"
        :class="selected === click ? 'text-accent' : 'text-ink-2'"
        >{{ TRIGGER_LABELS[click] }}</span
      >
      <span
        class="line-clamp-2 h-8 w-full shrink-0 text-xs leading-4"
        :class="!hasAction(preset[click]) && 'text-ink-3'"
        >{{ summary(click) }}</span
      >
    </button>
  </div>
</template>

<script setup lang="ts">
import type { ClickTrigger, GesturePreset } from "~/composables/useAgent";
import { describeAction, hasAction } from "~/utils/actions";
import { CLICKS, complete, TRIGGER_LABELS } from "~/utils/gestures";

const { preset, selected } = defineProps<{ preset: GesturePreset; selected: string | null }>();
const emit = defineEmits<{ select: [click: ClickTrigger] }>();

function summary(click: ClickTrigger) {
  const action = preset[click];
  if (!action) return click === "click" ? "Button's own" : "No action";
  if (!complete(action)) return "Choose an action";
  return action.type === "none" ? "No action" : describeAction(action);
}
</script>
