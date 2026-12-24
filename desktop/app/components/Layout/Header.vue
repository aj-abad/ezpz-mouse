<template>
  <header class="flex h-12 shrink-0 items-center gap-3 border-b border-line pl-5">
    <div class="flex w-36 shrink-0 items-center gap-2.5">
      <span class="text-sm font-semibold">ezPz</span>
    </div>
    <div v-if="device" class="flex min-w-0 items-center gap-3">
      <DeviceInfo :device="device" />
      <span class="flex items-center gap-1.5 text-xs text-ink-3">
        <BatteryIcon
          :percent="device.battery.percent"
          :charging="device.battery.charging"
          class="size-4" />
        <span class="tabular-nums">{{ device.battery.percent }}%</span>
        <IconLightning
          v-if="device.battery.charging"
          filled
          class="size-3 text-good"
          aria-label="Charging" />
      </span>
    </div>
    <span class="flex-1" />
    <WindowControls v-if="!isMac" />
  </header>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
const { state, device, pipeConnected, failure, dismissFailure } = useAgent();
const isMac = navigator.userAgent.includes("Mac");
</script>
