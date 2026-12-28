<template>
  <!-- Looks like the workspace links. Reka lets a single toggle group deselect; ignoring an empty value keeps one chosen. -->
  <ToggleGroupRoot
    :model-value="value"
    type="single"
    :aria-label="label"
    class="flex flex-wrap gap-1"
    @update:model-value="(next) => typeof next === 'string' && next && (value = next)">
    <ToggleGroupItem
      v-for="option in options"
      :key="option.value"
      :value="option.value"
      class="ui-chip flex shrink-0 relative h-8 items-center rounded-full border border-line px-2.5 text-sm whitespace-nowrap hover:bg-ink/5">
      {{ option.label }}
      <template v-if="option.value === active && active !== value">
        <span class="absolute top-0 right-1 size-1.5 rounded-full bg-accent" />
        <span class="sr-only">, in use</span>
      </template>
    </ToggleGroupItem>
  </ToggleGroupRoot>
</template>

<script setup lang="ts">
import { ToggleGroupItem, ToggleGroupRoot } from "reka-ui";

defineProps<{
  options: { value: string; label: string }[];
  label: string;
  /** The choice in effect, marked while a chip that only shows something is open instead. */
  active?: string;
}>();
const value = defineModel<string>({ required: true });
</script>

<style scoped>
.ui-chip[data-state="on"] {
  @apply bg-accent/12;
}
</style>
