<template>
  <TooltipRoot>
    <TooltipTrigger as-child>
      <slot />
    </TooltipTrigger>
    <TooltipPortal>
      <TooltipContent
        side="bottom"
        :side-offset="6"
        class="ui-tooltip z-50 max-w-64 rounded-md bg-ink px-2 py-1 text-xs font-medium text-on-ink">
        {{ text }}
      </TooltipContent>
    </TooltipPortal>
  </TooltipRoot>
</template>

<script setup lang="ts">
import { TooltipContent, TooltipPortal, TooltipRoot, TooltipTrigger } from "reka-ui";

defineProps<{ text: string }>();
</script>

<style scoped>
/* Reka puts the class on an element inside its positioning wrapper, which never gets this component's scope. */
:global(.ui-tooltip[data-state="delayed-open"]) {
  @apply animate-menu-in;
}
:global(.ui-tooltip[data-state="closed"]) {
  @apply animate-menu-out;
}
</style>
