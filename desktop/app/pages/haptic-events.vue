<template>
  <div class="flex h-full min-w-0 gap-3">
    <section
      aria-label="Haptic events"
      class="flex w-56 shrink-0 flex-col rounded-2xl bg-panel p-2">
      <div class="flex items-center justify-between py-0.5 pr-1 pl-2">
        <h2 class="text-xs font-semibold text-ink-2">Events</h2>
        <div class="flex">
          <button
            type="button"
            aria-label="New folder"
            title="New folder"
            class="grid size-7 place-items-center rounded-md text-ink-2 hover:bg-fill"
            @click="addFolder">
            <IconFolderPlus class="size-4" />
          </button>
          <button
            type="button"
            aria-label="New event"
            title="New event"
            class="grid size-7 place-items-center rounded-md text-ink-2 hover:bg-fill"
            @click="add()">
            <IconPlus class="size-4" />
          </button>
        </div>
      </div>
      <!-- The padding lets the last event scroll clear of the channel picker over the corner. -->
      <UIScrollArea class="min-h-0 flex-1" content-class="pb-10">
        <HapticEventsFolder
          v-for="folder in folders"
          :key="folder.id"
          :folder="folder"
          :events="events.filter((e) => e.folder === folder.id)"
          :current="current?.id"
          :renaming="renaming === folder.id"
          :event-menu="eventMenu"
          :open="!closed.has(folder.id)"
          @update:open="(open) => (open ? closed.delete(folder.id) : closed.add(folder.id))"
          @open="(id) => (openId = id)"
          @add="add(folder.id)"
          @start-rename="renaming = folder.id"
          @rename="(name) => renameFolder(folder, name)"
          @renamed="renaming = null"
          @remove="discardFolder(folder)" />
        <HapticEventsFolder
          v-if="loose.length"
          :events="loose"
          :current="current?.id"
          :titled="!!folders.length"
          :event-menu="eventMenu"
          @open="(id) => (openId = id)" />
        <p
          v-if="!events.length && !folders.length"
          class="px-2 py-3 text-xs leading-relaxed text-ink-3">
          No haptic events yet
        </p>
      </UIScrollArea>
    </section>

    <HapticEventsDetails
      v-if="current && state"
      ref="details"
      :event="current"
      :state="state"
      @change="(more) => change(current!, more)"
      @remove="discard(current!)" />
    <section
      v-else
      class="flex min-w-0 flex-1 flex-col items-center justify-center gap-3 rounded-2xl border border-dashed border-line bg-panel/60 p-8 text-center">
      <p class="max-w-80 text-sm leading-relaxed text-ink-3">
        Give an event a name and a haptic, and other apps can play it on your mouse by sending that
        name.
      </p>
      <UIButton size="sm" @click="add()">New event</UIButton>
    </section>
  </div>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useHapticEvents } from "~/composables/useHapticEvents";
import { eventCommand } from "~/utils/haptics";
import { IconCopy, IconFolder, IconFolderPlus, IconPlus, IconTrash } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { copyText } from "~/utils/menu";

definePageMeta({
  title: "Haptic events",
  description: "Named haptics other apps can play on your mouse.",
});

const { state } = useAgent();
const {
  events,
  folders,
  current,
  openId,
  change,
  create,
  discard,
  createFolder,
  renameFolder,
  discardFolder,
} = useHapticEvents();

const details = useTemplateRef("details");
const closed = reactive(new Set<string>());
const renaming = ref<string | null>(null);
const loose = computed(() => events.value.filter((e) => !e.folder));

async function add(folder: string | null = null) {
  const supported = state.value?.device?.haptics.waveforms ?? [];
  const waveform = supported.includes("Completed") ? "Completed" : (supported[0] ?? "Completed");
  if (!(await create(waveform, folder))) return;
  if (folder) closed.delete(folder);
  await nextTick();
  details.value?.editId();
}

async function addFolder() {
  renaming.value = await createFolder();
}

const eventMenu = (event: HapticEvent): MenuEntry[] => [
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
