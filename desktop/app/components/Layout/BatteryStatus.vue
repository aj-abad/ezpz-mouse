<template>
  <div class="flex items-center gap-1">
    <svg viewBox="0 0 24 24" class="w-5">
      <!-- Stroke straddles the outline, so width 4 yields a 2-unit offset -->
      <mask :id="boltMaskId" maskUnits="userSpaceOnUse" x="0" y="0" width="24" height="24">
        <rect width="24" height="24" fill="white" />
        <polygon
          :points="boltPoints"
          fill="black"
          stroke="black"
          stroke-width="4"
          stroke-linejoin="round" />
      </mask>
      <rect
        id="level"
        x="2"
        y="7"
        class="fill-ink"
        width="17"
        height="10"
        :mask="isCharging ? `url(#${boltMaskId})` : undefined"
        :style="{ clipPath: `inset(0 ${17 - levelWidth}px 0 0)` }" />
      <g id="battery-shell" class="fill-ink">
        <path
          v-if="isCharging"
          d="M4.00006,17.99984c-0.83333,0-1.54333-0.29333-2.13-0.88s-0.87667-1.29333-0.87-2.12v-6
        c0-0.83333,0.29333-1.54,0.88-2.12s1.29333-0.87333,2.12-0.88h14.05l-1.6,2h-12.45c-0.28,0-0.51667,0.09667-0.71,0.29
        s-0.29,0.43-0.29,0.71v6c0,0.28,0.09667,0.51667,0.29,0.71s0.43,0.29,0.71,0.29h11.83l-0.38,2H4.00006z" />
        <path
          v-else
          d="M4,18c-0.83333,0-1.54333-0.29333-2.13-0.88S0.99333,15.82667,1,15V9c0-0.83333,0.29333-1.54,0.88-2.12
        S3.17333,6.00667,4,6h13.5c0.83333,0,1.54333,0.29333,2.13,0.88S20.50667,8.17333,20.5,9v6c0,0.83333-0.29333,1.54333-0.88,2.13
        S18.32667,18.00667,17.5,18H4z M4,16h13.5c0.28667,0,0.52333-0.09667,0.71-0.29c0.18667-0.19333,0.28333-0.43,0.29-0.71V9
        c0-0.28667-0.09667-0.52333-0.29-0.71S17.78,8.00667,17.5,8H4C3.72,8,3.48333,8.09667,3.29,8.29S3,8.72,3,9v6
        c0,0.28,0.09667,0.51667,0.29,0.71S3.72,16,4,16z M21.5,14.5v-5H22c0.28667,0,0.52333,0.09667,0.71,0.29
        c0.18667,0.19333,0.28333,0.43,0.29,0.71v3c0,0.28-0.09667,0.51667-0.29,0.71S22.28,14.5,22,14.5H21.5z" />
      </g>
      <polygon v-if="isCharging" class="fill-good" :points="boltPoints" />
    </svg>

    <span class="tabular-nums font-medium" :class="levelClass"> {{ batteryPercent }}% </span>
  </div>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";

const { device } = useAgent();
const boltMaskId = useId();
const boltPoints = "17.68,17 18.38,13 15,13 19.8,7 20.33,7 19.63,11 23,11 18.2,17";

const isCharging = computed(() => device.value!.battery.charging);
const batteryPercent = computed(() => device.value!.battery.percent);
const levelWidth = computed(() => (batteryPercent.value / 100) * 17);

const levelClass = computed(() => {
  if (isCharging.value) return "fill-good text-good";
  if (batteryPercent.value < 15) return "fill-danger text-danger";
  if (batteryPercent.value < 50) return "fill-warn text-warn";
  return "fill-ink text-ink";
});
</script>
