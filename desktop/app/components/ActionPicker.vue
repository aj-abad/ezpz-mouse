<template>
  <PopoverRoot v-model:open="open">
    <PopoverTrigger
      :aria-label="`${label}: ${current.label}`"
      class="action-picker-trigger group flex h-10 w-full items-center gap-2 rounded-lg bg-field px-3 text-left text-sm ring-1 ring-line ring-inset hover:ring-fill-strong">
      <span class="min-w-0 flex-1 truncate">{{ current.label }}</span>
      <span v-if="current.hint" class="shrink-0 text-xs text-ink-3">{{ current.hint }}</span>
      <UIDropdownCaret />
    </PopoverTrigger>
    <PopoverPortal>
      <PopoverContent
        side="bottom"
        align="start"
        :side-offset="4"
        :collision-padding="12"
        class="action-picker-menu z-50 flex min-w-64 flex-col overflow-hidden rounded-xl bg-field shadow-lg ring-1 ring-line"
        @close-auto-focus="onCloseAutoFocus">
        <!-- Picking happens on each item's select, so choosing the current one again still closes the menu. -->
        <ListboxRoot :model-value="modelValue" highlight-on-hover class="flex min-h-0 flex-col">
          <ListboxFilter
            v-model="query"
            auto-focus
            placeholder="Search actions"
            :aria-label="`${label}: search actions`"
            class="h-10 shrink-0 border-b border-line bg-transparent px-3 text-sm outline-none! placeholder:text-ink-3" />
          <UIScrollArea overlay class="action-picker-list" :viewport-attrs="{ tabindex: -1 }">
            <ListboxContent class="p-1">
              <ListboxGroup v-for="group in groups" :key="group.name">
                <ListboxGroupLabel class="px-3 pt-2 pb-1 text-xs font-medium text-ink-3">{{
                  group.name
                }}</ListboxGroupLabel>
                <ListboxItem
                  v-for="choice in group.choices"
                  :key="choice.id"
                  :value="choice.id"
                  @select="pick(choice.id)"
                  class="relative flex h-9 cursor-default items-center gap-3 rounded-lg pr-8 pl-3 text-sm outline-none data-highlighted:bg-fill">
                  <span class="min-w-0 flex-1 truncate">{{ choice.label }}</span>
                  <span v-if="choice.hint" class="shrink-0 text-xs text-ink-3">{{
                    choice.hint
                  }}</span>
                  <ListboxItemIndicator class="absolute right-2.5">
                    <IconCheck class="size-4" />
                  </ListboxItemIndicator>
                </ListboxItem>
              </ListboxGroup>
              <p v-if="!groups.length" class="px-3 py-6 text-center text-sm text-ink-3">
                No actions match “{{ query }}”
              </p>
            </ListboxContent>
          </UIScrollArea>
        </ListboxRoot>
      </PopoverContent>
    </PopoverPortal>
  </PopoverRoot>
  <!-- The chosen action's own settings. -->
  <slot />
</template>

<script setup lang="ts">
import {
  ListboxContent,
  ListboxFilter,
  ListboxGroup,
  ListboxGroupLabel,
  ListboxItem,
  ListboxItemIndicator,
  ListboxRoot,
  PopoverContent,
  PopoverPortal,
  PopoverRoot,
  PopoverTrigger,
} from "reka-ui";

import type { ActionChoiceProps } from "~/composables/useActionChoices";
import { needsKeys, NO_SHORTCUTS, useActionChoices } from "~/composables/useActionChoices";
import { IconCheck } from "~/utils/icons";

/** Picks an action from a menu, where it's one setting among several. ActionList shows the same choices in place. */
const {
  modelValue,
  label,
  allowHold = true,
  defaultLabel,
  inheritLabel,
  profiles = false,
  currentName,
} = defineProps<ActionChoiceProps>();
const emit = defineEmits<{
  /** For a Shortcut, its name comes along, so the action can say it without looking it up. */
  "update:modelValue": [id: string, name?: string];
  /** A custom choice was picked and needs its keys; the editor records them once the menu has closed. */
  record: [];
}>();

const { query, groups, current, nameOf, refreshShortcuts } = useActionChoices(() => ({
  modelValue,
  label,
  allowHold,
  defaultLabel,
  inheritLabel,
  profiles,
  currentName,
}));

const open = ref(false);
watch(open, (isOpen) => {
  if (!isOpen) return;
  query.value = "";
  void refreshShortcuts();
});

let recordAfterClose = false;

function pick(value: string) {
  if (value === NO_SHORTCUTS) return;
  recordAfterClose = needsKeys(value);
  emit("update:modelValue", value, nameOf(value));
  open.value = false;
}

// Focus would go back to this trigger; when keys are wanted next, the editor's key field takes it instead.
function onCloseAutoFocus(event: Event) {
  if (!recordAfterClose) return;
  recordAfterClose = false;
  event.preventDefault();
  emit("record");
}
</script>

<style scoped>
.action-picker-trigger[data-state="open"] {
  @apply ring-ink;
}
/* Reka puts the class on an element inside its positioning wrapper, which never gets this component's scope. */
:global(.action-picker-menu) {
  width: var(--reka-popover-trigger-width);
  max-height: min(22rem, var(--reka-popover-content-available-height));
  transform-origin: var(--reka-popover-content-transform-origin);
}
:global(.action-picker-menu[data-state="open"]) {
  @apply animate-menu-in;
}
:global(.action-picker-menu[data-state="closed"]) {
  @apply animate-menu-out;
}
/* The menu's height less the search field's. */
.action-picker-list {
  max-height: calc(min(22rem, var(--reka-popover-content-available-height)) - 2.5rem);
}
</style>
