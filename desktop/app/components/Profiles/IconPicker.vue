<template>
  <!-- As wide as six 40px icons with their gaps and padding; the popover would otherwise shrink to fit the message. -->
  <UIScrollArea
    overlay
    class="icon-picker isolate h-50 w-69"
    :viewport-attrs="{ class: 'scroll-pt-10' }">
    <input
      v-model="query"
      aria-label="Search icons"
      placeholder="Search icons"
      spellcheck="false"
      class="sticky top-0 z-10 block h-10 w-full bg-field border-b border-b-line px-3 text-sm outline-none! placeholder:text-ink-3 focus:ring-ink" />
    <div class="grid grid-cols-6 gap-1 p-2">
      <button
        v-for="choice in shownChoices"
        :key="choice ?? ''"
        type="button"
        :aria-label="choice ? choice.replaceAll('-', ' ') : defaultLabel"
        :aria-pressed="profile.icon === choice"
        class="grid size-10 place-items-center rounded-lg"
        :class="
          profile.icon === choice ? 'bg-ink text-on-ink' : 'text-ink-2 hover:bg-fill hover:text-ink'
        "
        @click="pick(choice)">
        <ProfileAvatar
          :profile="{ name: profile.name, icon: choice, programs: profile.programs }"
          class="size-5 bg-transparent" />
      </button>
      <p v-if="!shownChoices.length" class="col-span-6 py-4 text-center text-xs text-ink-3">
        No icons found.
      </p>
    </div>
  </UIScrollArea>
</template>

<script setup lang="ts">
import type { ProfileSummary } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { PROFILE_ICON_CHOICES } from "~/utils/profileIcons";

const { profile } = defineProps<{ profile: ProfileSummary }>();
const emit = defineEmits<{ picked: [] }>();
const { attempt } = useAgent();

// No icon of its own comes first: the program's icon for a profile that follows programs, or else the initial.
const CHOICES = [null, ...PROFILE_ICON_CHOICES];
const defaultLabel = computed(() =>
  profile.programs[0] ? `${profile.programs[0]}'s icon` : "Initial",
);

const query = ref("");
// Searching leaves out the first choice, which has no name to match.
const shownChoices = computed(() => {
  const words = query.value.toLowerCase().split(/\s+/).filter(Boolean);
  if (!words.length) return CHOICES;
  return CHOICES.filter(
    (choice) => choice && words.every((word) => choice.replaceAll("-", " ").includes(word)),
  );
});

function pick(icon: string | null) {
  if (icon !== profile.icon)
    void attempt("setProfileIcon", { id: profile.id, icon }, "Couldn't change the icon");
  emit("picked");
}
</script>

<style scoped>
/* Keeps the thumb below the search field, and clear of the popover's rounded corner at the bottom. */
.icon-picker > :deep(.ui-scrollbar) {
  @apply pt-10.5 pb-2.5;
}
</style>
