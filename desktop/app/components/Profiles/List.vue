<template>
  <div role="toolbar" aria-label="Profiles" class="flex flex-col">
    <ProfilesListItem v-for="profile in profiles" :key="profile.id" :profile="profile" />

    <UiContextMenu :items="addMenu">
      <button
        type="button"
        class="flex shrink-0 items-center gap-1.5 rounded-lg p-1 text-ink-2 hover:bg-fill hover:text-ink"
        @click="create()">
        <span class="grid size-8 shrink-0 place-items-center rounded-sm bg-canvas">
          <IconPlus />
        </span>
        <span class="truncate px-1 text-sm font-medium">New profile</span>
      </button>
    </UiContextMenu>
  </div>
</template>

<script setup lang="ts">
import type { ProfileSummary } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { profileListKey } from "~/composables/useProfileList";
import { useProfileView } from "~/composables/useProfileView";
import { IconCopy, IconPlus } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { unusedProfileIcon } from "~/utils/profileIcons";

const { state, attempt } = useAgent();
const view = useProfileView();

const profiles = computed(() => state.value?.profiles ?? []);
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
