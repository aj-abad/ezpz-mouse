<template>
  <SwitchRoot
    v-model="checked"
    :id="id"
    :aria-label="ariaLabel"
    class="ui-switch relative inline-flex shrink-0 items-center rounded-full bg-fill-strong transition-colors"
    :class="size === 'sm' ? 'h-5 w-8' : 'h-6 w-10'">
    <SwitchThumb as-child>
      <motion.span
        class="block rounded-full shadow-sm"
        :class="[size === 'sm' ? 'size-4' : 'size-5', checked ? 'bg-on-ink' : 'bg-white']"
        :initial="false"
        :animate="{ x: checked ? (size === 'sm' ? 14 : 18) : 2 }"
        :transition="FAST" />
    </SwitchThumb>
  </SwitchRoot>
</template>

<script setup lang="ts">
import { motion } from "motion-v";
import { SwitchRoot, SwitchThumb } from "reka-ui";

import { FAST } from "~/utils/motion";

const { size = "md" } = defineProps<{ id?: string; ariaLabel?: string; size?: "sm" | "md" }>();
const checked = defineModel<boolean>({ required: true });
</script>

<style scoped>
.ui-switch[data-state="checked"] {
  @apply bg-ink;
}
</style>
