<template>
  <div class="relative flex h-full flex-col">
    <LayoutHeader />
    <div class="relative flex min-h-0 flex-1 flex-col">
      <LayoutNav v-if="isConnected" />
      <div class="flex min-h-0 min-w-0 flex-1 flex-col">
        <LayoutErrorToast />
        <main class="min-h-0 flex-1 overflow-y-auto px-5 pb-5">
          <LayoutEmptyState v-if="!isConnected" />
          <div v-else class="h-full">
            <slot />
          </div>
        </main>
      </div>
    </div>
    <LayoutResizeHandles v-if="resizeHandles" />
  </div>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import { shell } from "~/utils/shell";

const { device, pipeConnected, failure, dismissFailure } = useAgent();
const resizeHandles = shell !== null && !navigator.userAgent.includes("Mac");

const isConnected = computed(() => pipeConnected.value && device.value);
</script>
