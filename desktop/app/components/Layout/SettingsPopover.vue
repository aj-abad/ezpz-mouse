<template>
  <PopoverRoot v-model:open="open">
    <PopoverTrigger
      v-bind="$attrs"
      aria-label="Settings"
      title="Settings"
      class="settings-trigger grid size-8 shrink-0 place-items-center rounded-lg text-ink-2 hover:bg-fill hover:text-ink">
      <IconGear class="size-4.5" />
    </PopoverTrigger>
    <UIPopoverContent
      :open="open"
      align="end"
      aria-label="Settings"
      class="flex w-80 flex-col gap-4 p-5 text-sm">
      <SettingRow label="Start ezPz at sign-in" label-for="start-at-login">
        <UISwitch
          id="start-at-login"
          :model-value="state?.startAtLogin ?? true"
          @update:model-value="
            (enabled) =>
              attempt('setStartAtLogin', { enabled }, 'Couldn\'t change start at sign-in')
          " />
      </SettingRow>
      <SettingRow v-if="onPath !== null" label="Add ezpz to PATH" label-for="command-on-path">
        <UISwitch
          id="command-on-path"
          :model-value="onPath"
          @update:model-value="
            (enabled) => attempt('setCommandOnPath', { enabled }, 'Couldn\'t change the PATH')
          " />
      </SettingRow>
    </UIPopoverContent>
  </PopoverRoot>
</template>

<script setup lang="ts">
import { PopoverRoot, PopoverTrigger } from "reka-ui";

import { useAgent } from "~/composables/useAgent";
import { IconGear } from "~/utils/icons";

defineOptions({ inheritAttrs: false });

const { state, attempt } = useAgent();
const open = ref(false);
/** Null where this build or platform can't put it there. */
const onPath = computed(() => state.value?.command.onPath ?? null);
</script>

<style scoped>
.settings-trigger[data-state="open"] {
  @apply bg-fill text-ink;
}
</style>
