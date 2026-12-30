<template>
  <!-- Looks like a row of the profile list. -->
  <button
    type="button"
    class="relative flex w-full items-center gap-2 rounded-lg px-3 py-2 text-left text-ink hover:bg-fill hover:text-ink"
    :class="highlighted && 'bg-fill text-ink'">
    <motion.span
      v-if="pulse"
      :key="pulse"
      aria-hidden="true"
      class="pointer-events-none absolute inset-0 rounded-lg bg-accent/15"
      :initial="{ opacity: 1 }"
      :animate="{ opacity: 0 }"
      :transition="PULSE" />
    <span class="shrink-0">{{ label }}</span>
    <span class="ml-auto flex min-w-0 items-center gap-1.5 pl-1 text-ink-2">
      <span v-if="shared" class="sr-only">Also used by another app:</span>
      <ControlsModeIcon v-if="mode" :mode />
      <span class="truncate">{{ summary }}</span>
    </span>
  </button>
</template>

<script setup lang="ts">
import { motion } from "motion-v";

import { PULSE } from "~/utils/motion";

defineProps<{
  label: string;
  summary: string;
  mode?: "gesture" | "rose";
  customized?: boolean;
  shared?: boolean;
  highlighted?: boolean;
  pulse?: number;
}>();
</script>
