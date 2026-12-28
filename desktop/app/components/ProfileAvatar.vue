<template>
  <div
    class="rounded-sm flex items-center justify-center overflow-hidden"
    :class="icon && 'bg-canvas/50'">
    <component :is="icon" v-if="icon" aria-hidden="true" filled />
    <img
      v-else-if="programImage"
      :src="programImage"
      alt=""
      aria-hidden="true"
      class="object-contain size-full"
      draggable="false" />
    <span v-else aria-hidden="true" class="text-caption leading-none font-semibold">
      {{ initial }}
    </span>
  </div>
</template>

<script setup lang="ts">
import type { ProfileSummary } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { programIcon } from "~/composables/useProgramIcons";
import { DEFAULT_PROFILE_ICON, PROFILE_ICONS } from "~/utils/profileIcons";

/**
 * The default profile always wears the home icon. Any other wears its chosen icon; without one, its first program's
 * icon, or else its initial.
 */
const { profile } = defineProps<{
  profile: Pick<ProfileSummary, "name" | "icon"> & { id?: string; programs?: string[] };
}>();
const { state } = useAgent();

const programImage = computed(() => programIcon(profile.programs?.[0]));
const icon = computed(() => {
  const isDefault = !!profile.id && profile.id === state.value?.baseProfile;
  const name = isDefault ? DEFAULT_PROFILE_ICON : profile.icon;
  return name ? PROFILE_ICONS[name] : undefined;
});
const initial = computed(() => [...profile.name.trim()][0]?.toUpperCase() ?? "?");
</script>
