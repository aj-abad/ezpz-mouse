<template>
  <section :aria-label="panel.label" class="flex min-h-0 flex-col">
    <!-- Every control's settings share this frame: the way back, what it is, a way back to the default, and its
         settings. -->
    <UIContextMenu :items="selected ? menuFor(selected) : []">
      <!-- As tall as a row of the list, so opening one doesn't shift the column. -->
      <header class="flex h-10 shrink-0 items-center gap-1.5 p-1">
        <UITooltip :text="backLabel">
          <button
            type="button"
            :aria-label="backLabel"
            class="grid size-8 shrink-0 place-items-center rounded-sm bg-canvas text-ink-2 hover:bg-fill hover:text-ink"
            @click="back">
            <IconArrowLeft class="size-4.5" />
          </button>
        </UITooltip>
        <UITooltip :text="showHaptics ? hapticsHint : DESCRIPTIONS[panel.id]">
          <h2 tabindex="0" class="min-w-0 truncate rounded-sm px-1 text-sm font-medium">
            {{ showHaptics ? hapticsLabel : panel.label }}
          </h2>
        </UITooltip>
        <template v-if="selected?.customized && !showHaptics">
          <span class="size-1.5 shrink-0 rounded-full bg-accent" />
          <span class="sr-only">, changed</span>
          <UITooltip text="Reset to default">
            <button
              type="button"
              aria-label="Reset to default"
              class="ml-auto grid size-8 shrink-0 place-items-center rounded-lg text-ink-3 hover:bg-fill hover:text-ink"
              @click="reset(selected)">
              <IconArrowCounterClockwise class="size-4.5" />
            </button>
          </UITooltip>
        </template>
      </header>
    </UIContextMenu>
    <ButtonEditor
      v-if="device && selected?.button && selected.control.id !== 'thumbwheel' && !showHaptics"
      :button="selected.button"
      :binding="bindingFor(selected.button.id)"
      :apply="(binding) => apply(binding, selected!)"
      @open-presets="(id) => goTo('gestures', id)"
      @open-roses="(id) => goTo('roses', id)" />
    <!-- Reaches into the page's margin, which keeps the scrollbar clear of the fields. -->
    <UIScrollArea
      v-else-if="device"
      overlay
      class="-mr-3 min-h-0 flex-1"
      :viewport-attrs="{ class: 'fade-ends' }"
      content-class="flex flex-col gap-5 pt-4 pr-3 pb-6 text-sm">
      <ScrollWheelSettings v-if="!selected" :device />
      <HapticSettings v-else-if="showHaptics" :device />
      <ThumbWheelSettings v-else :device />
    </UIScrollArea>
    <button
      v-if="device && selected?.control.id === 'haptic' && !showHaptics"
      type="button"
      class="mt-2 flex h-11 shrink-0 items-center gap-3 rounded-lg bg-fill px-3 text-left text-sm hover:bg-fill-strong"
      @click="hapticsOpen = true">
      <span class="min-w-0 flex-1 truncate">{{ hapticsLabel }}</span>
      <IconCaretRight class="size-4 shrink-0 text-ink-3" />
    </button>
  </section>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import { useControls } from "~/composables/useControls";
import { usePage } from "~/composables/usePage";
import type { PanelId } from "~/utils/controlMap";
import { SCROLL_WHEEL_LABEL } from "~/utils/controlMap";
import { IconArrowCounterClockwise, IconArrowLeft, IconCaretRight } from "~/utils/icons";

const { device } = useAgent();
const { goTo } = usePage();
const { hapticsOpen, selected, back, bindingFor, menuFor, reset, apply } = useControls();

// Each control opens on what it does.
hapticsOpen.value = false;
const showHaptics = computed(() => hapticsOpen.value && selected.value?.control.id === "haptic");
const hapticsLabel = computed(() =>
  device.value?.forceButton ? "Press force and haptics" : "Haptics",
);
const hapticsHint = "How the panel feels under your thumb, in every profile.";
const backLabel = computed(() => (showHaptics.value ? "Haptic button" : "All controls"));

const panel = computed<{ id: PanelId; label: string }>(() =>
  selected.value
    ? { id: selected.value.control.id, label: selected.value.label }
    : { id: "scrollwheel", label: SCROLL_WHEEL_LABEL },
);

// Each says what the control is; what it does by default is said by its settings.
const DESCRIPTIONS: Record<PanelId, string> = {
  scrollwheel: "How the main wheel clicks, spins and scrolls.",
  thumbwheel: "The wheel under your thumb. It scrolls sideways, or runs an action each notch.",
  middle: "Pressing the scroll wheel straight down.",
  smartshift:
    "The button behind the wheel. By default it switches the wheel between clicking and free spin.",
  back: "The rear thumb button.",
  forward: "The front thumb button.",
  gesture: "The button in the thumb rest.",
  haptic: "The panel under your thumb. It clicks with a haptic tap rather than a switch.",
};
</script>
