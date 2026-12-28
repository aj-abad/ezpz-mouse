<template>
  <label class="inline-flex cursor-default items-center gap-2.5 text-sm">
    <CheckboxRoot
      v-model="checked"
      class="ui-checkbox flex size-4.5 items-center justify-center bg-field ring-1 ring-fill-strong ring-inset">
      <CheckboxIndicator>
        <IconCheck class="size-3.5 text-on-ink" />
      </CheckboxIndicator>
    </CheckboxRoot>
    {{ label }}
  </label>
</template>

<script setup lang="ts">
import { CheckboxIndicator, CheckboxRoot } from "reka-ui";

import { IconCheck } from "~/utils/icons";

defineProps<{ label: string }>();
const checked = defineModel<boolean>({ required: true });
</script>

<style scoped>
:deep(.ui-checkbox) {
  border-radius: 5px;
}
:deep(.ui-checkbox[data-state="checked"]) {
  @apply bg-ink ring-ink;
}
</style>
