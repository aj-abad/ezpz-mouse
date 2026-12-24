<template>
  <aside class="flex w-44 shrink-0 flex-col border-r border-line bg-panel/40 px-3 pt-4 pb-4">
    <nav aria-label="Workspace" class="flex flex-col gap-1">
      <button
        type="button"
        :disabled="!ready"
        :class="navClass('profiles')"
        :aria-current="page === 'profiles' ? 'page' : undefined"
        @click="goTo('profiles')">
        <IconStack class="size-4.5" :filled="page === 'profiles'" /> Profiles
      </button>
      <p class="mt-5 px-3 pb-1 text-xs font-semibold text-ink-3">Shared library</p>
      <button
        v-for="item in library"
        :key="item.id"
        type="button"
        :disabled="!ready"
        :class="navClass(item.id)"
        :aria-current="page === item.id ? 'page' : undefined"
        @click="goTo(item.id)">
        <component :is="item.icon" class="size-4.5" :filled="page === item.id" />
        {{ item.label }}
        <span class="ml-auto text-xxs font-normal text-ink-3 tabular-nums">{{ item.count }}</span>
      </button>
    </nav>
    <div class="mt-auto flex flex-col gap-3 px-2 pt-5">
      <div class="h-8"><EasySwitch v-if="ready && device?.hosts" :hosts="device.hosts" /></div>
      <p class="flex h-4 items-center gap-1.5 px-1 text-xxs text-ink-3">
        <span class="size-1.5 shrink-0 rounded-full" :class="ready ? 'bg-good' : 'bg-warn'" />{{
          ready ? "Mouse connected" : pipeConnected ? "Mouse disconnected" : "Reconnecting…"
        }}
      </p>
    </div>
  </aside>
</template>

<script setup lang="ts">
import { computed } from "vue";

import { useAgent } from "~/composables/useAgent";
import type { Page } from "~/composables/usePage";
import { usePage } from "~/composables/usePage";
import { sharedControlCount } from "~/utils/controlMap";
import { IconCircleHalf, IconKeyboard, IconPath } from "~/utils/icons";
const { state, device, pipeConnected, failure, dismissFailure } = useAgent();
const ready = computed(() => pipeConnected.value && !!device.value);
const { page, goTo } = usePage();
const shared = computed(() => (state.value ? sharedControlCount(state.value) : 0));
const library = computed(() => [
  {
    id: "gestures" as const,
    label: "Gestures",
    icon: IconPath,
    count: state.value?.gesturePresets.length ?? 0,
  },
  {
    id: "roses" as const,
    label: "Radial menus",
    icon: IconCircleHalf,
    count: state.value?.roseMenus.length ?? 0,
  },
  {
    id: "macros" as const,
    label: "Macros",
    icon: IconKeyboard,
    count: state.value?.macros.length ?? 0,
  },
]);
const titles: Record<Page, string> = {
  profiles: "Profiles",
  gestures: "Gestures",
  roses: "Radial menus",
  macros: "Macros",
};
const descriptions: Record<Page, string> = {
  profiles: "Choose a profile, then select a control to customize it.",
  gestures: "Turn a held button and a movement into an action.",
  roses: "Ring menus around the pointer, with folders as deep as you like.",
  macros: "Build reusable sequences of keys, text and clicks.",
};
const navClass = (id: Page) => [
  "flex h-9 w-full items-center gap-2.5 rounded-lg px-3 text-sm whitespace-nowrap font-medium transition-colors disabled:opacity-40",
  page.value === id ? "bg-accent/12 text-ink" : "text-ink-2 hover:bg-fill/60 hover:text-ink",
];
</script>

<style lang="postcss" scoped></style>
