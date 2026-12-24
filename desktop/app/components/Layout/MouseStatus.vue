<template>
  <Teleport to="body">
    <div class="mt-auto flex flex-col gap-3 px-2 pt-5 fixed bottom-4 left-4">
      <div class="h-8">
        <EasySwitch v-if="ready && device?.hosts" :hosts="device.hosts" />
      </div>
      <p class="flex h-4 items-center gap-1.5 px-1 text-xxs text-ink-3">
        <span class="size-1.5 shrink-0 rounded-full" :class="ready ? 'bg-good' : 'bg-warn'" />
        {{ ready ? "Mouse connected" : pipeConnected ? "Mouse disconnected" : "Reconnecting…" }}
      </p>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
const { device, pipeConnected } = useAgent();
const ready = computed(() => pipeConnected.value && !!device.value);
</script>
