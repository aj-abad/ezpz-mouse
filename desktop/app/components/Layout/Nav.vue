<template>
  <!-- Links replace, as goTo does, so Back and Alt+Left have no history to walk. -->
  <nav aria-label="Workspace" class="relative z-10 shrink-0">
    <!-- The viewport adds 2 below for its scrollbar, which makes the bottom padding match the top. -->
    <UiScrollArea
      orientation="horizontal"
      content-class="flex w-max gap-1 px-6 pt-6 pb-4"
      :viewport-attrs="{ tabindex: -1 }">
      <NuxtLink
        draggable="false"
        v-for="item in links"
        :key="item.href"
        :to="item.href"
        replace
        :aria-disabled="!ready"
        :tabindex="ready ? undefined : -1"
        class="shrink-0 rounded-full flex items-center border-line border hover:bg-ink/5 aria-disabled:pointer-events-none aria-disabled:opacity-40"
        exact-active-class="bg-accent/12">
        <component :is="item.icon" class="size-4.5 m-1.5" filled />
        <span class="ml-auto text-sm font-normal text-ink inline-block pr-3 whitespace-nowrap">
          {{ item.label }}
        </span>
      </NuxtLink>
    </UiScrollArea>
  </nav>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import { IconAsterisk, IconKeyboard, IconPath, IconStack, IconVibrate } from "~/utils/icons";
const { state, device, pipeConnected } = useAgent();
const ready = computed(() => pipeConnected.value && !!device.value);

const links = computed(() => [
  {
    href: "/",
    label: "Profiles",
    icon: IconStack,
    count: state.value?.profiles.length ?? 0,
  },

  {
    href: "/gestures",
    label: "Gestures",
    icon: IconPath,
    count: state.value?.gesturePresets.length ?? 0,
  },
  {
    href: "/radial-menus",
    label: "Radial menus",
    icon: IconAsterisk,
    count: state.value?.roseMenus.length ?? 0,
  },
  {
    href: "/macros",
    label: "Macros",
    icon: IconKeyboard,
    count: state.value?.macros.length ?? 0,
  },
  {
    href: "/haptic-events",
    label: "Haptic events",
    icon: IconVibrate,
    count: state.value?.hapticEvents.length ?? 0,
  },
]);
</script>
