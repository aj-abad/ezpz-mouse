<template>
  <div
    v-if="pattern"
    role="img"
    :aria-label="`${waveformLabel(waveform)} pattern`"
    class="flex items-center"
    :class="small ? 'gap-0.5' : 'gap-1.5'">
    <span
      v-for="(step, i) in pattern"
      :key="i"
      class="shrink-0 rounded-full"
      :class="[
        step.strength
          ? [HEIGHTS[step.strength], step.buzz ? 'bg-accent' : small ? 'bg-ink-2' : 'bg-ink']
          : 'bg-fill-strong',
        small ? (step.strength ? 'w-0.5' : 'size-0.5') : step.strength ? 'w-2.5' : 'size-2',
      ]" />
  </div>
  <p v-else-if="!small" class="text-sm text-ink-3">No pattern to show for this haptic</p>
</template>

<script setup lang="ts">
import { waveformLabel, waveformPattern } from "~/utils/haptics";

const { waveform, small = false } = defineProps<{ waveform: string; small?: boolean }>();

const HEIGHTS = computed(() =>
  small ? { 1: "h-1.5", 2: "h-2.5", 3: "h-3.5" } : { 1: "h-10", 2: "h-18", 3: "h-26" },
);
const pattern = computed(() => waveformPattern(waveform));
</script>
