<template>
  <span class="flex shrink-0">
    <component :is="MODES[mode].icon" class="size-3.5" aria-hidden="true" />
    <span class="sr-only">{{ MODES[mode].label }}:</span>
  </span>
</template>

<script setup lang="ts">
import { IconGestures, IconRadials } from "#components";

defineProps<{ mode: "gesture" | "rose" }>();

const MODES = {
  gesture: { icon: IconGestures, label: "Gestures" },
  rose: { icon: IconRadials, label: "Radial menu" },
};
</script>
