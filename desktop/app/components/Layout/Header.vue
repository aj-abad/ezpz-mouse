<template>
  <div v-if="isMac" class="h-7 shrink-0" />
  <header class="flex h-10 shrink-0 items-center border-b border-line pl-5">
    <div class="flex shrink-0 items-center gap-1 mr-8" aria-hidden="true">
      <BrandIcon class="w-15" />
    </div>
    <div v-if="device" class="flex min-w-0 items-center gap-3">
      <DeviceInfo :device />
      <BatteryStatus />
    </div>
    <span class="flex-1" />
    <WindowControls v-if="!isMac" />
  </header>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";

import BatteryStatus from "./BatteryStatus.vue";
const { device } = useAgent();
const isMac = navigator.userAgent.includes("Mac");
</script>
