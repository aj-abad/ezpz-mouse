<template>
  <div class="flex items-center justify-center @container-size">
    <div ref="map" class="control-map relative aspect-390/270">
      <LazyMouseModel role="img" aria-label="Mouse" class="absolute inset-0 text-ink-3" />

      <svg
        class="pointer-events-none absolute inset-0 size-full overflow-visible"
        :viewBox="`0 0 ${DRAWING.width} ${DRAWING.height}`"
        fill="none"
        aria-hidden="true">
        <g
          v-for="{ control, customized } in items"
          :key="control.id"
          class="light-dots transition-opacity duration-150 ease-out *:origin-center *:transform-fill"
          :class="
            selected && control !== selected.control && control.id !== active && 'opacity-50'
          ">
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
            class="fill-black/15 transition duration-150 ease-out"
            :class="control.id === active ? 'scale-100 opacity-100' : 'scale-50 opacity-0'" />
          <circle
            :cx="control.spot.x"
            :cy="control.spot.y"
            r="8.6"
            stroke-width="0.7"
            class="control-dot transition"
            :class="[
              control.id === active ? 'fill-ink stroke-ink' : 'fill-white stroke-black/15',
              control.id === pressed && 'scale-90',
            ]" />
          <circle
            :cx="control.spot.x"
            :cy="control.spot.y"
            r="2.75"
            class="transition"
            :class="[
              control.id === active
                ? 'fill-on-ink'
                : customized
                  ? 'fill-accent'
                  : 'fill-fill-strong',
              control.id === pressed && 'scale-90',
            ]" />
        </g>
      </svg>

      <!-- What you click; the dot it sits on is drawn above. Kept out of the tab order, as the list reaches every control. -->
      <UIContextMenu v-for="item in items" :key="item.control.id" :items="menuFor(item)">
        <button
          type="button"
          tabindex="-1"
          :aria-label="item.label"
          :aria-pressed="selected === item"
          class="control-target absolute aspect-square -translate-1/2 cursor-pointer rounded-full"
          :style="spotStyle(item.control)"
          @click="openControl = item.control.id"
          @pointerdown="pressed = item.control.id"
          @pointerup="pressed = null"
          @pointerenter="hovered = item.control.id"
          @pointerleave="((pressed = null), (hovered = null))" />
      </UIContextMenu>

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
          <p class="mt-0.5 flex items-center gap-1.5 text-caption text-ink-3">
            <ControlsModeIcon v-if="described.mode" :mode="described.mode" />
            <span class="line-clamp-2">{{ described.summary }}</span>
          </p>
        </motion.div>
      </AnimatePresence>
    </div>
  </div>
</template>

<script setup lang="ts">
import { usePreferredReducedMotion, useTimeoutFn } from "@vueuse/core";
import { AnimatePresence, motion } from "motion-v";

import type { ControlPulse } from "~/composables/useControls";
import { useControls } from "~/composables/useControls";
import type { Control, ControlId } from "~/utils/controlMap";
import { DRAWING } from "~/utils/controlMap";
import { BASE, EASE_OUT, EXIT, FAST, PULSE } from "~/utils/motion";

defineProps<{ pulse: ControlPulse | null }>();
/** The control under the pointer, on the drawing or in the list. */
const hovered = defineModel<ControlId | null>("hovered", { required: true });

const { items, openControl, selected, panelOpen, menuFor } = useControls();

// The mouse shrinks to make room for a control's settings. It takes its new size at once and a transform plays
// the change, as resizing the canvas would redraw the model on every frame.
const map = useTemplateRef("map");
const reducedMotion = usePreferredReducedMotion();
let before: DOMRect | undefined;
let resizing: Animation | undefined;
// Sync, as the page has already changed the column's width by the time this component's other watchers run.
watch(panelOpen, () => (before = map.value?.getBoundingClientRect()), { flush: "sync" });
watch(
  panelOpen,
  () => {
    resizing?.cancel();
    if (!map.value || !before?.width || reducedMotion.value === "reduce") return;
    const after = map.value.getBoundingClientRect();
    const x = before.left + before.width / 2 - (after.left + after.width / 2);
    const y = before.top + before.height / 2 - (after.top + after.height / 2);
    resizing = map.value.animate(
      [
        { transform: `translate(${x}px, ${y}px) scale(${before.width / after.width})` },
        { transform: "none" },
      ],
      { duration: BASE.duration! * 1000, easing: `cubic-bezier(${EASE_OUT.join()})` },
    );
  },
  { flush: "post" },
);

const pressed = ref<ControlId | null>(null);
const active = computed(() => hovered.value ?? selected.value?.control.id ?? null);

const describedId = ref<ControlId | null>(null);
const described = computed(() => items.value.find((item) => item.control.id === describedId.value));
// Outlasts the gap between two controls, so the one popover moves across instead of closing and reopening.
const { start: hide, stop: keep } = useTimeoutFn(() => (describedId.value = null), 80, {
  immediate: false,
});
watch(hovered, (id) => {
  if (!id) return void hide();
  keep();
  describedId.value = id;
});

const spotStyle = ({ spot }: Control) => ({
  left: `${(spot.x / DRAWING.width) * 100}%`,
  top: `${(spot.y / DRAWING.height) * 100}%`,
});
</script>

<style lang="postcss" scoped>
.control-map {
  width: min(100cqw, 100cqh * 390 / 270, 44rem);
}
.control-dot {
  filter: drop-shadow(0 1px 3px rgb(0 0 0 / 0.22));
}
.control-target {
  width: 8.5%;
}
</style>
