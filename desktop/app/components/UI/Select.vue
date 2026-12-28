<template>
  <SelectRoot v-model="value">
    <SelectTrigger
      :aria-label="label"
      class="group flex h-10 w-full items-center justify-between gap-2 rounded-lg bg-field px-3 text-sm ring-1 ring-line ring-inset hover:ring-fill-strong data-[state=open]:ring-ink">
      <SelectValue />
      <UIDropdownCaret />
    </SelectTrigger>
    <SelectPortal>
      <SelectContent
        position="popper"
        :side-offset="4"
        class="ui-select-menu z-50 overflow-hidden rounded-xl bg-field p-1 shadow-lg ring-1 ring-line data-[state=closed]:animate-menu-out data-[state=open]:animate-menu-in">
        <UIScrollArea
          overlay
          select-viewport
          :viewport-attrs="{ tabindex: -1 }"
          class="ui-select-list">
          <SelectItem
            v-for="option in options"
            :key="option.value"
            :value="option.value"
            class="relative flex h-9 cursor-default items-center rounded-lg pr-8 pl-3 text-sm outline-none data-highlighted:bg-fill">
            <SelectItemText>{{ option.label }}</SelectItemText>
            <SelectItemIndicator class="absolute right-2.5">
              <IconCheck class="size-4" />
            </SelectItemIndicator>
          </SelectItem>
        </UIScrollArea>
      </SelectContent>
    </SelectPortal>
  </SelectRoot>
</template>

<script setup lang="ts">
import {
  SelectContent,
  SelectItem,
  SelectItemIndicator,
  SelectItemText,
  SelectPortal,
  SelectRoot,
  SelectTrigger,
  SelectValue,
} from "reka-ui";

import { IconCheck } from "~/utils/icons";

/** The accessible name; the trigger shows the chosen option instead. */
defineProps<{ options: { value: string; label: string }[]; label: string }>();
const value = defineModel<string>({ required: true });
</script>

<style lang="postcss" scoped>
/* Reka puts the class on an element inside its positioning wrapper, which never gets this component's scope. */
:global(.ui-select-menu) {
  min-width: var(--reka-select-trigger-width);
  transform-origin: var(--reka-select-content-transform-origin);
}
/* The menu's height less its padding. */
.ui-select-list {
  max-height: calc(min(18rem, var(--reka-select-content-available-height)) - 0.5rem);
}
</style>
