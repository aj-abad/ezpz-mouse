<template>
  <div class="flex flex-col gap-2">
    <input
      v-model="query"
      aria-label="Search icons"
      placeholder="Search icons"
      spellcheck="false"
      class="h-8 rounded-lg bg-field px-3 text-xs ring-1 ring-line ring-inset outline-none! placeholder:text-ink-3 focus:ring-ink" />
    <UiScrollArea class="h-40" content-class="grid grid-cols-7 gap-1 pr-2">
      <button
        v-for="choice in shownChoices"
        :key="choice ?? ''"
        type="button"
        :aria-label="choice ? choice.replaceAll('-', ' ') : defaultLabel"
        :aria-pressed="profile.icon === choice"
        class="grid size-9 place-items-center rounded-lg transition-colors duration-150"
        :class="
          profile.icon === choice ? 'bg-ink text-on-ink' : 'text-ink-2 hover:bg-fill hover:text-ink'
        "
        @click="pick(choice)">
        <ProfileAvatar
          :profile="{ name: profile.name, icon: choice, programs: profile.programs }"
          class="size-5 bg-transparent" />
      </button>
      <p v-if="!shownChoices.length" class="col-span-7 py-4 text-center text-xs text-ink-3">
        No icons match “{{ query }}”
      </p>
    </UiScrollArea>
  </div>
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
