<template>
  <UiContextMenu :items="menu">
    <div
      ref="row"
      class="relative flex shrink-0 items-center gap-1.5 rounded-lg p-1"
      :class="
        shown
          ? 'bg-accent/12 text-ink ring-1 ring-accent/25 ring-inset'
          : 'text-ink-2 hover:bg-fill hover:text-ink'
      ">
      <!-- Fills the row behind the icon and name, which have clicks of their own. -->
      <UiTooltip :text="tooltip">
        <button
          type="button"
          :aria-label="label"
          :aria-pressed="shown"
          class="absolute inset-0 rounded-lg"
          @click="choose"
          @keydown.f2.prevent="startRenaming" />
      </UiTooltip>

      <ProfileAvatar
        v-if="fixedIcon"
        :profile="profile"
        class="pointer-events-none relative size-8 shrink-0" />
      <PopoverRoot v-else v-model:open="pickingIcon">
        <!-- Anchored by hand: inside the context menu and tooltip, a nested anchor would anchor those instead. -->
        <PopoverAnchor as="template" :reference="row ?? undefined" />
        <UiTooltip text="Change icon">
          <PopoverTrigger
            :aria-label="`Change ${profile.name}'s icon`"
            class="relative shrink-0 rounded-sm hover:ring-2 hover:ring-line">
            <ProfileAvatar :profile="profile" class="size-8" />
          </PopoverTrigger>
        </UiTooltip>
        <UiPopoverContent :open="pickingIcon" class="w-76 p-4">
          <ProfilesIconPicker :profile="profile" @picked="pickingIcon = false" />
        </UiPopoverContent>
      </PopoverRoot>

      <InlineRename
        v-if="renamable && renaming === profile.id"
        class="relative"
        :value="profile.name"
        label="Profile name"
        :maxlength="40"
        @save="rename"
        @cancel="stopRenaming" />
      <span
        v-else-if="!renamable"
        class="pointer-events-none relative min-w-0 truncate px-1 text-sm font-medium">
        {{ profile.name }}
      </span>
      <UiTooltip v-else text="Rename">
        <button
          type="button"
          :aria-label="`Rename ${profile.name}`"
          class="relative min-w-0 cursor-text truncate rounded-sm px-1 text-sm font-medium hover:bg-fill-strong"
          @click="startRenaming">
          {{ profile.name }}
        </button>
      </UiTooltip>

      <UiSwitch
        v-if="isGame"
        v-model="gameEnabled"
        :aria-label="`Run ${profile.name} in fullscreen programs`"
        class="ml-auto" />
      <IconAppWindow
        v-else-if="!switchable"
        class="pointer-events-none relative size-4 shrink-0 text-ink-3" />
      <span
        v-if="inUse && !shown"
        class="pointer-events-none relative size-1.5 shrink-0 rounded-full bg-accent"
        aria-hidden="true" />

      <PopoverRoot v-model:open="assigning">
        <PopoverAnchor as="template" :reference="row ?? undefined" />
        <UiPopoverContent :open="assigning" class="w-76 p-4">
          <ProfilesGameExceptions v-if="isGame" />
          <ProfilesProgramPicker v-else :profile="profile" />
        </UiPopoverContent>
      </PopoverRoot>
    </div>
  </UiContextMenu>
</template>

<script setup lang="ts">
import { PopoverAnchor, PopoverRoot, PopoverTrigger } from "reka-ui";

import type { ProfileSummary } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { profileListKey } from "~/composables/useProfileList";
import { useProfileView } from "~/composables/useProfileView";
import {
  IconAppWindow,
  IconCheckCircle,
  IconCopy,
  IconImage,
  IconPencilSimple,
  IconTrash,
} from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { isGameProfile, isRenamable, isSwitchable } from "~/utils/profiles";

const { profile } = defineProps<{ profile: ProfileSummary }>();

const { renaming, create } = inject(profileListKey)!;
const { state, attempt } = useAgent();
const view = useProfileView();

const row = useTemplateRef("row");
const pickingIcon = ref(false);
const assigning = ref(false);

const shown = computed(() => profile.id === view.profile.value?.id);
const inUse = computed(() => profile.id === state.value?.selectedProfile);
const renamable = computed(() => isRenamable(profile));
const isGame = computed(() => isGameProfile(profile));
/** The default and game profiles keep their own icons, so they have none to choose. */
const fixedIcon = computed(() => isGame.value || profile.id === state.value?.baseProfile);
const gameEnabled = computed({
  get: () => state.value?.game.enabled ?? false,
  set: (enabled) =>
    void attempt(
      "setGameEnabled",
      { enabled },
      `Couldn't turn ${profile.name} ${enabled ? "on" : "off"}`,
    ),
});
/** A profile that follows programs, or the game profile, can't be put to use by hand. */
const switchable = computed(() => isSwitchable(profile));
/** One profile always stays without programs, to run everywhere else. */
const lastSwitchable = computed(
  () => switchable.value && (state.value?.profiles.filter(isSwitchable).length ?? 0) <= 1,
);

const gameStatus = computed(() => (gameEnabled.value ? "runs in fullscreen programs" : "off"));

const label = computed(() => {
  if (isGame.value) return `${profile.name}, ${gameStatus.value}`;
  if (!switchable.value) return `Runs in ${profile.programs.join(", ")}`;
  return inUse.value ? `${profile.name}, in use` : profile.name;
});

const tooltip = computed(() => {
  if (isGame.value) return `${profile.name} · ${gameStatus.value}`;
  if (!switchable.value) return `${profile.name} · runs in ${profile.programs.join(", ")}`;
  if (inUse.value && !shown.value) return `${profile.name} · active`;
  return inUse.value ? "In use" : "Use this profile";
});

const useEntry = computed<MenuEntry>(() => {
  if (isGame.value)
    return {
      label: "Run in fullscreen programs",
      icon: IconCheckCircle,
      checked: gameEnabled.value,
      select: () => (gameEnabled.value = !gameEnabled.value),
    };
  return switchable.value
    ? { label: "Use this profile", icon: IconCheckCircle, disabled: inUse.value, select: choose }
    : { label: "Runs with its programs", icon: IconAppWindow, disabled: true, select: () => {} };
});

const menu = computed<MenuEntry[]>(() => [
  useEntry.value,
  ...(renamable.value ? [{ label: "Rename", icon: IconPencilSimple, select: startRenaming }] : []),
  ...(fixedIcon.value
    ? []
    : [{ label: "Change icon…", icon: IconImage, select: () => (pickingIcon.value = true) }]),
  ...(state.value?.followsPrograms
    ? [
        {
          label: isGame.value ? "Exceptions…" : "Assign to programs…",
          icon: IconAppWindow,
          select: () => (assigning.value = true),
        },
      ]
    : []),
  { label: "Duplicate", icon: IconCopy, select: () => create(profile) },
  ...(isGame.value
    ? []
    : ([
        "separator",
        {
          label: "Delete",
          icon: IconTrash,
          danger: true,
          disabled: lastSwitchable.value,
          select: remove,
        },
      ] satisfies MenuEntry[])),
]);

// A profile that follows programs, or the game profile, is only shown for editing; any other one is also put to use.
async function choose() {
  view.view(profile.id);
  if (!switchable.value || inUse.value) return;
  await attempt("switchProfile", { id: profile.id }, "Couldn't switch profiles");
}

function startRenaming() {
  if (renamable.value) renaming.value = profile.id;
}

function stopRenaming() {
  // Another item may be renaming already, and closing this one mustn't close that.
  if (renaming.value === profile.id) renaming.value = null;
}

async function rename(name: string) {
  stopRenaming();
  await attempt("renameProfile", { id: profile.id, name }, "Couldn't rename the profile");
}

async function remove() {
  await attempt("deleteProfile", { id: profile.id }, "Couldn't delete the profile");
}
</script>
