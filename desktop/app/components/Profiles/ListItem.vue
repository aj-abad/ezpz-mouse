<template>
  <UiContextMenu :items="menu">
    <div
      ref="row"
      class="blur-ends-row relative flex shrink-0 items-center gap-1.5 rounded-lg p-1"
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
          @click="edit"
          @dblclick="activate"
          @keydown.f2.prevent="startRenaming" />
      </UiTooltip>

      <ProfileAvatar
        v-if="builtIn"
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
        v-if="!builtIn && renaming === profile.id"
        class="relative"
        :value="profile.name"
        label="Profile name"
        :maxlength="40"
        @save="rename"
        @cancel="stopRenaming" />
      <span
        v-else-if="builtIn"
        class="pointer-events-none relative min-w-0 truncate px-1 text-sm font-medium">
        {{ profile.name }}
      </span>
      <!-- For the pointer only: the row's button selects from the keyboard, and F2 on it renames. -->
      <UiTooltip v-else text="Double-click to rename">
        <span
          class="relative min-w-0 truncate rounded-sm px-1 text-sm font-medium"
          @click="edit"
          @dblclick="startRenaming">
          {{ profile.name }}
        </span>
      </UiTooltip>

      <span
        v-if="inUse"
        class="pointer-events-none relative size-1.5 shrink-0 rounded-full bg-accent"
        aria-hidden="true" />

      <UiSwitch
        v-if="isGame"
        v-model="gameEnabled"
        :aria-label="`Run ${profile.name} in fullscreen programs`"
        class="ml-auto" />
      <IconAppWindow
        v-else-if="profile.programs.length"
        class="pointer-events-none relative ml-auto size-4 shrink-0 text-ink-3" />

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
  IconGameController,
  IconImage,
  IconPencilSimple,
  IconTrash,
} from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { isBuiltInProfile, isGameProfile } from "~/utils/profiles";

const { profile } = defineProps<{ profile: ProfileSummary }>();

const { renaming, create } = inject(profileListKey)!;
const { state, attempt } = useAgent();
const view = useProfileView();

const row = useTemplateRef("row");
const pickingIcon = ref(false);
const assigning = ref(false);

const shown = computed(() => profile.id === view.profile.value?.id);
const inUse = computed(() => profile.id === state.value?.selectedProfile);
const builtIn = computed(() => isBuiltInProfile(profile));
const isGame = computed(() => isGameProfile(profile));
const gameEnabled = computed({
  get: () => state.value?.game.enabled ?? false,
  set: (enabled) =>
    void attempt(
      "setGameEnabled",
      { enabled },
      `Couldn't turn ${profile.name} ${enabled ? "on" : "off"}`,
    ),
});

/** When it runs without being the active profile. */
const runsBySelf = computed(() => {
  if (isGame.value) return gameEnabled.value ? "runs in fullscreen programs" : "off in fullscreen";
  return profile.programs.length ? `runs in ${profile.programs.join(", ")}` : null;
});
const label = computed(() =>
  [profile.name, runsBySelf.value, inUse.value && "in use"].filter(Boolean).join(", "),
);
const tooltip = computed(() => {
  const use = inUse.value ? "In use" : "Double-click to use";
  return runsBySelf.value ? `${profile.name} · ${runsBySelf.value} · ${use}` : use;
});

const menu = computed<MenuEntry[]>(() => [
  { label: "Use this profile", icon: IconCheckCircle, disabled: inUse.value, select: activate },
  ...(isGame.value
    ? [
        {
          label: "Run in fullscreen programs",
          icon: IconGameController,
          checked: gameEnabled.value,
          select: () => (gameEnabled.value = !gameEnabled.value),
        },
      ]
    : []),
  ...(builtIn.value
    ? []
    : [
        { label: "Rename", icon: IconPencilSimple, select: startRenaming },
        { label: "Change icon…", icon: IconImage, select: () => (pickingIcon.value = true) },
      ]),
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
  ...(builtIn.value
    ? []
    : ([
        "separator",
        {
          label: "Delete",
          icon: IconTrash,
          danger: true,
          select: remove,
        },
      ] satisfies MenuEntry[])),
]);

/** Shows the profile for editing; the one in use keeps running. */
const edit = () => view.view(profile.id);

/** Makes it the active profile, and shows it. */
async function activate() {
  edit();
  if (inUse.value) return;
  await attempt("switchProfile", { id: profile.id }, "Couldn't switch profiles");
}

function startRenaming() {
  if (!builtIn.value) renaming.value = profile.id;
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
