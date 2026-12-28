<template>
  <div class="h-full flex text-center items-center justify-center">
    <div class="flex max-w-sm flex-col items-center text-center">
      <MouseDrawing class="measure opacity-30 mb-8" :weight="1.2" />

      <h2 class="text-xl font-medium">
        {{ pipeConnected ? "Mouse disconnected" : "Starting ezPz..." }}
      </h2>
      <p class="measure mt-1 text-ink-2 text-pretty">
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

const { state, pipeConnected } = useAgent();
</script>

<style lang="postcss" scoped>
.measure {
  width: 40ch;
}
</style>
