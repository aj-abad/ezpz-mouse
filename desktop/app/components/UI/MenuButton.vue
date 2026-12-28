<template>
  <DropdownMenuRoot :modal="false">
    <DropdownMenuTrigger
      v-bind="$attrs"
      :aria-label="label"
      :title="label"
      class="ui-menu-button grid size-8 shrink-0 place-items-center rounded-lg text-ink-3 hover:bg-fill hover:text-ink">
      <IconDotsThree class="size-4.5" />
    </DropdownMenuTrigger>
    <DropdownMenuPortal>
      <DropdownMenuContent
        align="end"
        :side-offset="4"
        :collision-padding="8"
        class="ui-dropdown-menu z-50 min-w-48 rounded-xl bg-field p-1 shadow-lg ring-1 ring-line"
        @close-auto-focus="onClosed">
        <UIScrollArea overlay class="ui-dropdown-menu-list" :viewport-attrs="{ tabindex: -1 }">
          <template v-for="(entry, i) in items" :key="i">
            <DropdownMenuSeparator v-if="entry === 'separator'" class="mx-2 my-1 h-px bg-line" />
            <DropdownMenuItem
              v-else
              :disabled="entry.disabled"
              class="flex h-8 cursor-default items-center gap-2.5 rounded-lg pr-3 pl-2.5 text-sm outline-none data-disabled:opacity-40"
              :class="
                entry.danger
                  ? 'text-danger data-highlighted:bg-danger data-highlighted:text-white'
                  : 'data-highlighted:bg-fill'
              "
              @select="run(entry)">
              <component
                :is="entry.icon ?? 'span'"
                class="size-4 shrink-0"
                :class="!entry.danger && 'text-ink-2'" />
              <span class="flex-1 truncate">{{ entry.label }}</span>
              <IconCheck v-if="entry.checked" class="size-4 shrink-0" />
            </DropdownMenuItem>
          </template>
        </UIScrollArea>
      </DropdownMenuContent>
    </DropdownMenuPortal>
  </DropdownMenuRoot>
</template>

<script setup lang="ts">
import {
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuPortal,
  DropdownMenuRoot,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "reka-ui";

import { IconCheck, IconDotsThree } from "~/utils/icons";
import type { MenuAction, MenuEntry } from "~/utils/menu";

defineOptions({ inheritAttrs: false });
/** Shows from a visible button what `UIContextMenu` shows on a right-click. */
defineProps<{ items: MenuEntry[]; label: string }>();

let chose = false;
function run(entry: MenuAction) {
  chose = true;
  setTimeout(entry.select);
}
/** Focus goes back to the button, unless an item ran: it may have opened a field, which would lose it. */
function onClosed(event: Event) {
  if (chose) event.preventDefault();
  chose = false;
}
</script>

<style scoped>
.ui-menu-button[data-state="open"] {
  @apply bg-fill text-ink;
}
/* Reka puts the class on an element inside its positioning wrapper, which never gets this component's scope. */
:global(.ui-dropdown-menu) {
  transform-origin: var(--reka-dropdown-menu-content-transform-origin);
}
:global(.ui-dropdown-menu[data-state="open"]) {
  @apply animate-menu-in;
}
:global(.ui-dropdown-menu[data-state="closed"]) {
  @apply animate-menu-out;
}
/* The room available less the menu's padding. */
.ui-dropdown-menu-list {
  max-height: calc(var(--reka-dropdown-menu-content-available-height, 100dvh) - 0.5rem);
}
</style>
