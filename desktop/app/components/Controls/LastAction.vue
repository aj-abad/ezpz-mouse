<template>
  <!-- Names the gesture, click or radial menu option that just ran, for a moment. -->
  <p class="relative h-5 text-sm text-ink-3" aria-live="polite">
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
</template>

<script setup lang="ts">
import { useTimeoutFn } from "@vueuse/core";
import { AnimatePresence, motion } from "motion-v";

import { useAgent } from "~/composables/useAgent";
import { useControls } from "~/composables/useControls";
import { describeRoseItem, roseLevel, useRoseMenus } from "~/composables/useRoseMenus";
import { EXIT, FAST } from "~/utils/motion";

const { device, lastGesture, lastClick, lastRose } = useAgent();
const { bindingFor } = useControls();
const roses = useRoseMenus();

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
</script>
