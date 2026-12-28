<template>
  <AnimatePresence :initial="false">
    <motion.div
      v-if="failure"
      :key="failure.id"
      class="absolute top-4 right-6 z-50 w-96 max-w-[calc(100%-3rem)]"
      :initial="{ opacity: 0 }"
      :animate="{ opacity: 1 }"
      :exit="{ opacity: 0, transition: EXIT }"
      :transition="BASE">
      <div
        role="alert"
        class="flex items-center gap-2.5 rounded-xl bg-field py-1.5 pr-1.5 pl-4 text-sm shadow-lg ring-1 ring-danger/40">
        <IconWarningCircle class="size-4 shrink-0 text-danger" />
        <p class="line-clamp-3 min-w-0 flex-1 wrap-break-word py-1" :title="failure.message">
          {{ failure.message }}
        </p>
        <button
          type="button"
          aria-label="Dismiss"
          class="grid size-7 shrink-0 place-items-center rounded-full text-ink-3 hover:bg-fill hover:text-ink"
          @click="dismissFailure">
          <IconX class="size-3.5" />
        </button>
      </div>
    </motion.div>
  </AnimatePresence>
</template>

<script setup lang="ts">
import { AnimatePresence, motion } from "motion-v";

import { useAgent } from "~/composables/useAgent";
import { IconWarningCircle, IconX } from "~/utils/icons";
import { BASE, EXIT } from "~/utils/motion";
const { failure, dismissFailure } = useAgent();
</script>
