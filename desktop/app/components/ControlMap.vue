<template>
  <div class="relative aspect-390/270 w-full max-w-140">
    <MouseDrawing role="img" aria-label="Mouse" class="absolute inset-0 size-full text-ink-3" />

    <!-- The dots share one SVG rather than being elements of their own: at fractional spots, elements each snap
         to the pixel grid separately, so they shimmered against the drawing. -->
    <svg
      class="pointer-events-none absolute inset-0 size-full overflow-visible"
      :viewBox="`0 0 ${DRAWING.width} ${DRAWING.height}`"
      fill="none"
      aria-hidden="true">
      <g
        v-for="{ control, customized } in items"
        :key="control.id"
        class="light-dots transition-opacity duration-150 ease-out *:origin-center *:transform-fill"
        :class="selected && control.id !== selected && control.id !== active && 'opacity-50'">
        <!-- Pressing the control on the mouse sends a ring out from its dot, so you can find it by pressing it. -->
        <motion.circle
          v-if="pulse?.id === control.id"
          :key="pulse.n"
          :cx="control.spot.x"
          :cy="control.spot.y"
          r="8.6"
          stroke-width="1.4"
          class="stroke-accent"
          :initial="{ scale: 1, opacity: 0.9 }"
          :animate="{ scale: 2.4, opacity: 0 }"
          :transition="PULSE" />
        <!-- A soft halo on hover says the dot can be clicked. -->
        <circle
          :cx="control.spot.x"
          :cy="control.spot.y"
          r="13.8"
          class="fill-ink/10 transition-[opacity,scale] duration-150 ease-out"
          :class="control.id === active ? 'scale-100 opacity-100' : 'scale-50 opacity-0'" />
        <circle
          :cx="control.spot.x"
          :cy="control.spot.y"
          r="8.6"
          stroke-width="0.7"
          class="drop-shadow-[0_1px_3px_rgb(0_0_0/0.22)] transition-[fill,stroke,scale]"
          :class="[
            control.id === active ? 'fill-ink stroke-ink' : 'fill-white stroke-black/15',
            control.id === pressed && 'scale-90',
          ]" />
        <circle
          :cx="control.spot.x"
          :cy="control.spot.y"
          r="2.75"
          class="transition-[fill,scale]"
          :class="[
            control.id === active ? 'fill-on-ink' : customized ? 'fill-accent' : 'fill-fill-strong',
            control.id === pressed && 'scale-90',
          ]" />
      </g>
    </svg>

    <!-- What you click; the dot it sits on is drawn above. Kept out of the tab order, as the list reaches every control. -->
    <UiContextMenu
      v-for="item in items"
      :key="item.control.id"
      :items="menu?.(item.control.id) ?? []">
      <button
        type="button"
        tabindex="-1"
        :aria-label="item.label"
        :aria-pressed="selected === item.control.id"
        class="absolute aspect-square w-[8.5%] -translate-1/2 cursor-pointer rounded-full"
        :style="spotStyle(item.control)"
        @click="emit('select', item.control.id)"
        @pointerdown="pressed = item.control.id"
        @pointerup="pressed = null"
        @pointerenter="emit('hover', item.control.id)"
        @pointerleave="((pressed = null), emit('hover', null))" />
    </UiContextMenu>

    <!-- Not a Reka popover: its dismissable layer would swallow the Escape that closes a control's settings.
         Hidden from screen readers, as the list already says the same. -->
    <AnimatePresence>
      <motion.div
        v-if="described"
        aria-hidden="true"
        class="pointer-events-none absolute z-30 -mt-6 w-max max-w-64 origin-bottom -translate-x-1/2 -translate-y-full rounded-xl bg-field px-3 py-2 shadow-lg ring-1 ring-line"
        :style="spotStyle(described.control)"
        :initial="{ opacity: 0, scale: 0.97 }"
        :animate="{ opacity: 1, scale: 1 }"
        :exit="{ opacity: 0, transition: EXIT }"
        :transition="FAST">
        <p class="flex items-center gap-2 text-sm font-medium">
          {{ described.label }}
          <span v-if="described.customized" class="size-1.5 shrink-0 rounded-full bg-accent" />
        </p>
        <p class="mt-0.5 line-clamp-2 text-[13px] text-ink-3">{{ described.summary }}</p>
      </motion.div>
    </AnimatePresence>
  </div>
</template>

<script setup lang="ts">
import { useTimeoutFn } from "@vueuse/core";
import { AnimatePresence, motion } from "motion-v";

import type { Control, ControlId } from "~/utils/controlMap";
import { DRAWING } from "~/utils/controlMap";
import type { MenuEntry } from "~/utils/menu";
import { EXIT, FAST, PULSE } from "~/utils/motion";

const { items, selected, hovered } = defineProps<{
  /** The controls this mouse has. */
  items: { control: Control; label: string; summary: string; customized: boolean }[];
  selected: ControlId | null;
  /** The control under the pointer, on the drawing or in the list. */
  hovered: ControlId | null;
  /** The control last pressed on the mouse; `n` counts presses, so each one plays again. */
  pulse: { id: ControlId; n: number } | null;
  /** What right-clicking a control's dot offers. */
  menu?: (id: ControlId) => MenuEntry[];
}>();
const emit = defineEmits<{ select: [id: ControlId]; hover: [id: ControlId | null] }>();

const pressed = ref<ControlId | null>(null);
const active = computed(() => hovered ?? selected);

const describedId = ref<ControlId | null>(null);
const described = computed(() => items.find((item) => item.control.id === describedId.value));
// Outlasts the gap between two controls, so the one popover moves across instead of closing and reopening.
const { start: hide, stop: keep } = useTimeoutFn(() => (describedId.value = null), 80, {
  immediate: false,
});
watch(
  () => hovered,
  (id) => {
    if (!id) return void hide();
    keep();
    describedId.value = id;
  },
);

const spotStyle = ({ spot }: Control) => ({
  left: `${(spot.x / DRAWING.width) * 100}%`,
  top: `${(spot.y / DRAWING.height) * 100}%`,
});
</script>
