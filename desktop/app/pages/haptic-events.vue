<template>
  <!-- Placed against the layout's workspace rather than its scroller, as the profile list is. -->
  <HapticEventsList
    class="absolute inset-y-0 left-0 w-62"
    :current="current?.id"
    :event-menu="eventMenu"
    @open="(id) => (openId = id)"
    @rename="startRename"
    @add="add" />

  <div v-if="current && state" class="flex h-full pl-54">
    <div class="flex min-w-0 grow flex-col px-6">
      <HapticEventsBreadcrumb
        v-model:renaming="renaming"
        class="shrink-0"
        :event="current"
        :ids="events.map((e) => e.id)"
        :menu="eventMenu(current)"
        @rename="(id) => change(current!, { id })" />

      <div class="flex min-h-0 grow flex-col items-center justify-center gap-6">
        <div class="flex h-26 items-center">
          <HapticEventsPattern :waveform="current.waveform" />
        </div>
        <UIButton
          variant="secondary"
          size="sm"
          :disabled="!hapticsOn"
          :aria-label="`Play ${waveformLabel(current.waveform)}`"
          @click="play(current.waveform)">
          <IconPlay filled class="size-4" /> Play
        </UIButton>
        <p v-if="!hapticsOn" class="max-w-64 text-center text-xs text-warn">
          Haptic feedback is off, so events won't play. Turn it on in
          <button type="button" class="font-medium underline" @click="goTo('profiles')">
            Profiles</button
          >.
        </p>
      </div>

      <section aria-labelledby="send-event" class="flex shrink-0 flex-col gap-1">
        <div class="flex h-8 items-center justify-between gap-3">
          <h2 id="send-event" class="truncate text-xs font-medium text-ink-3">
            Send from another app
          </h2>
          <CommandPathButton class="shrink-0" />
        </div>
        <div class="flex items-center gap-2 rounded-lg bg-ink/5 p-1 pl-3">
          <code class="min-w-0 flex-1 py-1 font-mono text-xs leading-5 wrap-anywhere select-text"
            ><template v-for="(word, i) in command.split(' ')" :key="i"
              ><span class="inline-block max-w-full">{{ word }}</span
              >{{ " " }}</template
            ></code
          >
          <CopyButton class="shrink-0 self-end" :text="command" label="Copy" what="command" />
        </div>
      </section>
    </div>

    <div class="flex min-h-0 w-72 shrink-0 flex-col">
      <h2 class="flex h-8 shrink-0 items-center px-3 text-xs font-medium text-ink-3">Haptic</h2>
      <HapticEventsWaveformList
        :waveforms="waveforms"
        :selected="current.waveform"
        @pick="pickWaveform" />
    </div>
  </div>

  <div v-else class="flex h-full flex-col items-center justify-center gap-4 pl-54 text-center">
    <div class="max-w-80">
      <h1 class="text-lg font-medium">No haptic events</h1>
      <p class="mt-1 text-sm text-ink-3">
        Give an event an ID and a haptic, and other apps can play it on your mouse by sending that
        ID.
      </p>
    </div>
    <UIButton size="sm" @click="add(null)">New event</UIButton>
  </div>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useHapticEvents } from "~/composables/useHapticEvents";
import { usePage } from "~/composables/usePage";
import { eventCommand, waveformLabel } from "~/utils/haptics";
import { IconCopy, IconFolder, IconPencilSimple, IconPlay, IconTrash } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { copyText } from "~/utils/menu";

definePageMeta({
  title: "Haptic events",
  description: "Named haptics other apps can play on your mouse.",
});

const { state, attempt } = useAgent();
const { goTo } = usePage();
const { events, folders, current, openId, change, create, discard } = useHapticEvents();

/** The event whose ID is being edited, so opening another one ends it. */
const renamingId = ref<string | null>(null);
const renaming = computed({
  get: () => !!current.value && renamingId.value === current.value.id,
  set: (on) => (renamingId.value = on ? (current.value?.id ?? null) : null),
});
function startRename(id: string) {
  openId.value = id;
  renamingId.value = id;
}

const hapticsOn = computed(() => !!state.value?.device?.haptics.enabled);
const play = (waveform: string) => attempt("playHaptic", { waveform }, "Couldn't play the haptic");

const supported = computed(() => state.value?.device?.haptics.waveforms ?? []);
const waveforms = computed(() => {
  const chosen = current.value?.waveform;
  // One saved with another mouse stays listed, so the list always shows the choice.
  return !chosen || supported.value.includes(chosen)
    ? supported.value
    : [...supported.value, chosen];
});
function pickWaveform(waveform: string) {
  if (current.value && waveform !== current.value.waveform)
    void change(current.value, { waveform });
  if (hapticsOn.value) void play(waveform);
}

const command = computed(() =>
  state.value && current.value ? eventCommand(state.value.command, current.value.id) : "",
);

async function add(folder: string | null) {
  const waveform = supported.value.includes("Completed")
    ? "Completed"
    : (supported.value[0] ?? "Completed");
  if (await create(waveform, folder)) renaming.value = true;
}

const eventMenu = (event: HapticEvent): MenuEntry[] => [
  { label: "Rename", icon: IconPencilSimple, select: () => startRename(event.id) },
  {
    label: "Copy command",
    icon: IconCopy,
    select: () => copyText(eventCommand(state.value!.command, event.id), "command"),
  },
  ...(folders.value.length
    ? [
        "separator" as const,
        ...folders.value.map((folder) => ({
          label: `Move to ${folder.name}`,
          icon: IconFolder,
          checked: event.folder === folder.id,
          disabled: event.folder === folder.id,
          select: () => void change(event, { folder: folder.id }),
        })),
        {
          label: "Remove from folder",
          disabled: !event.folder,
          select: () => void change(event, { folder: null }),
        },
      ]
    : []),
  "separator",
  { label: "Delete event", icon: IconTrash, danger: true, select: () => void discard(event) },
];
</script>
