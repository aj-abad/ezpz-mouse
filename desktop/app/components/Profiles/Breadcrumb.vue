<template>
  <h1 class="flex h-8 min-w-0 items-center gap-1.5 text-lg font-medium">
    <span class="shrink-0 text-ink-3">Profiles</span>
    <template v-if="profile">
      <IconCaretRight class="size-4 shrink-0 text-ink-3" />
      <InlineRename
        v-if="renamingId === profile.id"
        class="max-w-64"
        :value="profile.name"
        label="Profile name"
        :maxlength="40"
        @save="rename"
        @cancel="renamingId = null" />
      <UiTooltip v-else-if="!isBuiltInProfile(profile)" text="Rename">
        <button
          type="button"
          :aria-label="`${profile.name}, rename`"
          class="-mx-1 min-w-0 cursor-text truncate rounded-md px-1 hover:bg-fill"
          @click="renamingId = profile.id">
          {{ profile.name }}
        </button>
      </UiTooltip>
      <span v-else class="min-w-0 truncate">{{ profile.name }}</span>
    </template>
  </h1>
  <p class="text-xs mt-1">
    <span v-if="profile?.id === 'game'">
      Full-screen apps use this profile if enabled, unless excluded or overridden by a more specific
      profile.
    </span>
    <span v-else>&nbsp;</span>
  </p>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import { useProfileView } from "~/composables/useProfileView";
import { IconCaretRight } from "~/utils/icons";
import { isBuiltInProfile } from "~/utils/profiles";

const { attempt } = useAgent();
const { profile } = useProfileView();

/** The profile being renamed, by ID: a button on the mouse can bring up another one while its name is open. */
const renamingId = ref<string | null>(null);
watch(
  () => profile.value?.id,
  () => (renamingId.value = null),
);

async function rename(name: string) {
  const id = renamingId.value;
  renamingId.value = null;
  if (id) await attempt("renameProfile", { id, name }, "Couldn't rename the profile");
}
</script>
