<template>
  <SettingRow
    v-if="onPath !== null"
    label="Add ezpz to PATH"
    :label-for="id"
    description="Lets terminals and hooks run ezpz by name. Restart open apps to pick it up.">
    <UiSwitch
      :id="id"
      :model-value="onPath"
      @update:model-value="
        (enabled) => attempt('setCommandOnPath', { enabled }, 'Couldn\'t change the PATH')
      " />
  </SettingRow>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";

const { state, attempt } = useAgent();
const id = useId();
/** Null where this build or platform can't put it there. */
const onPath = computed(() => state.value?.command.onPath ?? null);
</script>
