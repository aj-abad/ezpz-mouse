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
      class="ui-chip flex h-8 shrink-0 items-center rounded-full border border-line px-2.5 text-sm whitespace-nowrap hover:bg-ink/5">
      {{ option.label }}
    </ToggleGroupItem>
  </ToggleGroupRoot>
</template>

<script setup lang="ts">
import { ToggleGroupItem, ToggleGroupRoot } from "reka-ui";

defineProps<{ options: { value: string; label: string }[]; label: string }>();
const value = defineModel<string>({ required: true });
</script>

<style scoped>
.ui-chip[data-state="on"] {
  @apply bg-accent/12;
}
</style>
