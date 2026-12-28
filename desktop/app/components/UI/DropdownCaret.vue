<template>
  <IconCaretDown class="ui-caret size-4.5 shrink-0 text-ink-2 transition-transform duration-100" />
</template>

<script setup lang="ts">
import { IconCaretDown } from "~/utils/icons";
</script>

<style scoped>
/* The trigger around the caret is the group. */
.group[data-state="open"] .ui-caret {
  @apply rotate-180;
}
</style>
