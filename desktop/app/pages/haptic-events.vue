<template>
  <div class="flex h-full">
    <!-- Reaches the window's edges through the page's margins, so rows scroll out of sight there. -->
    <HapticEventsList class="-mb-5 -ml-5 w-60 shrink-0" />

    <!-- Starts below the nav, level with the first event. -->
    <div v-if="current" class="flex min-w-0 grow pt-20">
      <div class="flex min-w-0 grow flex-col px-6">
        <HapticEventsBreadcrumb class="shrink-0" :event="current" />
        <HapticEventsPreview class="min-h-0 grow" :event="current" />
        <HapticEventsSendCommand class="shrink-0" :event="current" />
      </div>
      <HapticEventsWaveformList class="w-72 shrink-0" :event="current" />
    </div>

    <div v-else class="flex grow flex-col items-center justify-center gap-4 text-center">
      <div class="max-w-80">
        <h1 class="text-lg font-medium">No haptic events</h1>
        <p class="mt-1 text-sm text-ink-3">
          Give an event an ID and a haptic, and other apps can play it on your mouse by sending that
          ID.
        </p>
      </div>
      <UIButton size="sm" @click="create()">New event</UIButton>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useHapticEvents } from "~/composables/useHapticEvents";

definePageMeta({
  title: "Haptic events",
  description: "Named haptics other apps can play on your mouse.",
});

const { current, create } = useHapticEvents();
</script>
