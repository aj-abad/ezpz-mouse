<template>
  <!-- Looks like a row of the profile list. -->
  <button
    type="button"
    class="relative flex h-10 w-full items-center gap-2 rounded-lg px-3 text-left text-ink-2 hover:bg-fill hover:text-ink"
    :class="highlighted && 'bg-fill text-ink'">
    <motion.span
      v-if="pulse"
      :key="pulse"
      aria-hidden="true"
      class="pointer-events-none absolute inset-0 rounded-lg bg-accent/15"
      :initial="{ opacity: 1 }"
      :animate="{ opacity: 0 }"
      :transition="PULSE" />
    <span class="shrink-0 text-sm font-medium">{{ label }}</span>
    <span v-if="customized" class="size-1.5 shrink-0 rounded-full bg-accent" />
    <span v-if="customized" class="sr-only">, changed</span>
    <span class="ml-auto flex min-w-0 items-center gap-1.5 pl-1 text-caption text-ink-3">
      <IconWarning v-if="shared" class="size-3.5 shrink-0 text-warn" />
      <span v-if="shared" class="sr-only">Also used by another app:</span>
      <span class="truncate">{{ summary }}</span>
    </span>
  </button>
</template>

<script setup lang="ts">
import { motion } from "motion-v";

import { IconWarning } from "~/utils/icons";
import { PULSE } from "~/utils/motion";

defineProps<{
  label: string;
  /** What it does now. */
  summary: string;
  customized?: boolean;
  /** Another app has it too. */
  shared?: boolean;
  /** Its dot on the drawing is under the pointer. */
  highlighted?: boolean;
  /** Changes with each press on the mouse, so each one plays. */
  pulse?: number;
}>();
</script>
