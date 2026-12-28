<template>
  <!-- Isolated, so its rows stay under the nav they scroll behind. -->
  <UIScrollArea
    overlay
    class="profile-list isolate"
    content-class="px-5 pt-20 pb-4"
    :viewport-attrs="{ class: 'blur-ends scroll-pt-20 scroll-pb-16' }">
    <div role="toolbar" aria-label="Profiles" class="flex flex-col">
      <div class="mb-3 flex flex-col">
        <ProfilesListItem v-for="profile in builtIn" :key="profile.id" :profile="profile" />
      </div>
      <ProfilesListItem v-for="profile in custom" :key="profile.id" :profile="profile" />

      <UIContextMenu :items="addMenu">
        <button
          type="button"
          class="blur-ends-pinned sticky bottom-4 mt-2 flex shrink-0 items-center gap-1.5 rounded-lg bg-ink/5 p-1 text-ink-2 hover:bg-fill"
          @click="create()">
          <span class="grid size-8 shrink-0 place-items-center">
            <IconPlus class="size-6" />
          </span>
          <span class="grow truncate px-1 text-sm font-medium">New profile</span>
          <!-- As wide as the icon, which centres the label. -->
          <span class="size-8 shrink-0" />
        </button>
      </UIContextMenu>
    </div>
  </UIScrollArea>
</template>

<script setup lang="ts">
import type { ProfileSummary } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { profileListKey } from "~/composables/useProfileList";
import { useProfileView } from "~/composables/useProfileView";
import { IconCopy, IconPlus } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { unusedProfileIcon } from "~/utils/profileIcons";
import { isBuiltInProfile, isGameProfile } from "~/utils/profiles";

const { state, attempt } = useAgent();
const view = useProfileView();

/** Without knowing what's in front, the game profile would never run. */
const profiles = computed(() =>
  (state.value?.profiles ?? []).filter((p) => state.value?.followsPrograms || !isGameProfile(p)),
);
/** The default profile, then the game profile, which the agent lists last. */
const builtIn = computed(() => profiles.value.filter(isBuiltInProfile));
const custom = computed(() => profiles.value.filter((p) => !isBuiltInProfile(p)));
/** The profile the page shows and edits. */
const shown = computed(() => view.profile.value);

/** The profile whose name is being edited in place. */
const renaming = ref<string | null>(null);

// A new profile is in use straight away and opens for naming, the way a new folder does.
async function create(source?: ProfileSummary) {
  const taken = new Set(profiles.value.map((p) => p.name));
  const base = source ? `${source.name} copy` : "New profile";
  let name = base;
  for (let n = 2; taken.has(name); n++) name = `${base} ${n}`;
  // The default profile's home icon is its own, so a copy of it gets another, as a new profile does.
  const icon =
    source && source.id !== state.value?.baseProfile
      ? source.icon
      : unusedProfileIcon(profiles.value);
  const params = { name, icon, ...(source && { copyFrom: source.id }) };
  if (!(await attempt("createProfile", params, "Couldn't add a profile"))) return;
  const created = state.value?.selectedProfile;
  if (created) view.view(created);
  renaming.value = created ?? null;
}

const addMenu = computed<MenuEntry[]>(() => [
  { label: "New profile", icon: IconPlus, select: () => create() },
  ...(shown.value
    ? [
        {
          label: `Duplicate ${shown.value.name}`,
          icon: IconCopy,
          select: () => create(shown.value!),
        },
      ]
    : []),
]);

provide(profileListKey, { renaming, create });
</script>

<style scoped>
/* Keeps the scrollbar clear of the nav the rows scroll behind. */
.profile-list > :deep(.ui-scrollbar) {
  @apply mt-20 mb-4 opacity-0 transition-opacity delay-500 duration-200;
}
/* Shown for the keyboard too, which scrolls the list without the pointer over it. */
.profile-list:is(:hover, :has(:focus-visible)) > :deep(.ui-scrollbar) {
  @apply opacity-100 delay-0;
}
</style>
