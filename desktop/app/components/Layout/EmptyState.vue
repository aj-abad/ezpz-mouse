<template>
  <div class="h-full flex text-center items-center justify-center">
    <div class="flex max-w-sm flex-col items-center text-center">
      <MouseDrawing class="opacity-30 mb-8 w-[40ch]" :weight="1.2" />

      <h2 class="text-xl font-medium">
        {{ pipeConnected ? "Mouse disconnected" : "Starting ezPz..." }}
      </h2>
      <p class="mt-1 text-ink-2 text-pretty w-[40ch]">
        <span v-if="pipeConnected">
          {{
            state?.error ||
            "Make sure the mouse is turned on and connected to this computer via Bluetooth or Logi Bolt receiver."
          }}
        </span>
        <span v-else> Getting the background helper ready. </span>
      </p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import { shell } from "~/utils/shell";

const { state, device, pipeConnected, failure, dismissFailure } = useAgent();
</script>
