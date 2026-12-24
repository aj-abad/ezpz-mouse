<template>
  <nav aria-label="Workspace" class="flex gap-1 px-6 py-6">
    <NuxtLink
      v-for="item in links"
      :key="item.href"
      :disabled="!ready"
      :to="item.href"
      class="rounded-full flex items-center border-line border">
      <component :is="item.icon" class="size-4.5 m-1.5" filled />
      <span class="ml-auto text-sm font-normal text-ink inline-block pr-3">
        {{ item.label }}
      </span>
    </NuxtLink>
  </nav>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import { usePage } from "~/composables/usePage";
import { sharedControlCount } from "~/utils/controlMap";
import { IconCircleHalf, IconKeyboard, IconPath, IconStack } from "~/utils/icons";
const { state, device, pipeConnected, failure, dismissFailure } = useAgent();
const ready = computed(() => pipeConnected.value && !!device.value);
const { page } = usePage();
const shared = computed(() => (state.value ? sharedControlCount(state.value) : 0));

const links = computed(() => [
  {
    href: "/",
    label: "Profiles",
    icon: IconStack,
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
    icon: IconCircleHalf,
    count: state.value?.roseMenus.length ?? 0,
  },
  {
    href: "/macros",
    label: "Macros",
    icon: IconKeyboard,
    count: state.value?.macros.length ?? 0,
  },
]);

const navClass = (href: string) => [
  page.value === href ? "" : "text-ink-2 hover:bg-fill/60 hover:text-ink",
];
</script>

<style lang="postcss" scoped>
.router-link {
  &-active {
    @apply bg-accent/12 text-ink;
  }
}
</style>
