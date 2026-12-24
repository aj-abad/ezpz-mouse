<template>
  <svg viewBox="0 0 1024 1024" width="1024" height="1024">
    <defs>
      <linearGradient
        :id="`${id}-g1_0`"
        gradientUnits="userSpaceOnUse"
        x1="3.984"
        y1="0"
        x2="15.94"
        y2="19.95">
        <stop offset="0" stop-color="#EDE4FF" stop-opacity="0.75" />
        <stop offset="1" stop-color="#BC98FF" stop-opacity="0.6" />
      </linearGradient>
      <linearGradient
        :id="`${id}-g0_0`"
        gradientUnits="userSpaceOnUse"
        x1="2.504"
        y1="0"
        x2="10.02"
        y2="16.94">
        <stop offset="0" stop-color="#CDB0FF" stop-opacity="0.95" />
        <stop offset="1" stop-color="#9D6BFF" stop-opacity="0.9" />
      </linearGradient>
    </defs>
    <g>
      <g transform="translate(455.84 393.44) scale(27.9552) translate(-9.9600 -9.9750)">
        <circle
          cx="9.96"
          cy="9.98"
          r="5"
          fill="none"
          :stroke="`url(#${id}-g1_0)`"
          stroke-width="2" />
        <circle
          cx="9.96"
          cy="9.98"
          r="9"
          fill="none"
          :stroke="`url(#${id}-g1_0)`"
          stroke-width="2" />
      </g>
    </g>
    <g>
      <g transform="translate(630.56 655.52) scale(33.0096) translate(-6.2611 -8.4676)">
        <path
          d="M5.88027 12.4112L11.0384 12.4112C12.394 12.4112 12.9513 11.188 12.1427 10.3691L2.2271 0.453516C1.348-0.435939 0 0.049036 0 1.33262L0 15.3973C0 16.5521 1.26228 17.0188 2.22821 16.0633Z"
          :fill="`url(#${id}-g0_0)`" />
      </g>
    </g>
  </svg>
</template>
<script setup lang="ts">
const id = useId();
</script>
