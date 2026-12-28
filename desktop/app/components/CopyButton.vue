<template>
  <UIButton variant="secondary" size="sm" @click="copy">
    <component :is="copied ? IconCheck : IconCopy" class="size-4" />
    {{ label }}
    <span class="sr-only" role="status">{{ copied ? "Copied" : "" }}</span>
  </UIButton>
</template>

<script setup lang="ts">
import { useTimeoutFn } from "@vueuse/core";

import { IconCheck, IconCopy } from "~/utils/icons";
import { copyText } from "~/utils/menu";

const { text, label, what } = defineProps<{
  text: string;
  label: string;
  /** Names it if copying fails. */
  what: string;
}>();

const copied = ref(false);
const { start } = useTimeoutFn(() => (copied.value = false), 2000, { immediate: false });
async function copy() {
  copied.value = await copyText(text, what);
  start();
}
watch(
  () => text,
  () => (copied.value = false),
);
</script>
