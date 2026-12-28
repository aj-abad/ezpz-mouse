<template>
  <UIButton
    v-if="onPath !== null"
    variant="secondary"
    size="sm"
    class="self-start"
    @click="attempt('setCommandOnPath', { enabled: !onPath }, 'Couldn\'t change the PATH')">
    {{ onPath ? "Remove from PATH" : "Add to PATH" }}
  </UIButton>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";

const { state, attempt } = useAgent();
/** Null where this build or platform can't put it there. */
const onPath = computed(() => state.value?.command.onPath ?? null);
</script>
