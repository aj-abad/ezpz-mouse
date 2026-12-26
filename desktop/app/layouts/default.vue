<template>
  <div class="relative flex h-full flex-col">
    <LayoutHeader />
    <!-- Positioned, and nothing between it and the page is, so a page can place a column behind the links. -->
    <div class="relative flex min-h-0 flex-1 flex-col">
      <LayoutNav />
      <div class="flex min-h-0 min-w-0 flex-1 flex-col">
        <AnimatePresence :initial="false">
          <!-- Leave footer recovery actions reachable while the error is showing. -->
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

        <main class="min-h-0 flex-1 overflow-y-auto px-6 pb-5">
          <div v-if="!pipeConnected || !device" class="grid h-full place-items-center">
            <div class="flex max-w-sm flex-col items-center text-center">
              <MouseDrawing :weight="2.5" aria-hidden="true" class="mb-3 w-36 text-ink-3" />
              <h2 class="text-lg font-semibold">
                {{ pipeConnected ? "Connect your MX Master" : "Starting ezPz" }}
              </h2>
              <p class="mt-1 text-sm text-ink-3">
                {{
                  pipeConnected
                    ? (state?.error ??
                      "Turn the mouse on and connect it to this computer over Bluetooth. It appears here on its own.")
                    : "Getting the background helper ready. It runs your buttons, even with this window closed."
                }}
              </p>
            </div>
          </div>
          <div v-show="pipeConnected && device" class="h-full">
            <slot />
          </div>
        </main>
      </div>
    </div>
    <LayoutMouseStatus />
    <LayoutResizeHandles v-if="resizeHandles" />
  </div>
</template>

<script setup lang="ts">
import { AnimatePresence, motion } from "motion-v";

import { useAgent } from "~/composables/useAgent";
import { IconWarningCircle, IconX } from "~/utils/icons";
import { BASE, EXIT } from "~/utils/motion";
import { shell } from "~/utils/shell";

const route = useRoute();
const { state, device, pipeConnected, failure, dismissFailure } = useAgent();
const resizeHandles = shell !== null && !navigator.userAgent.includes("Mac");
</script>
