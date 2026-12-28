<template>
  <!-- Laid out as the profile list is: full height, under the workspace links and the pinned button. -->
  <nav aria-label="Haptic events" class="isolate">
    <UIScrollArea
      overlay
      class="h-full [&>.ui-scrollbar]:mt-20 [&>.ui-scrollbar]:mb-4"
      content-class="px-6 pt-20 pb-4"
      :viewport-attrs="{ class: 'blur-ends scroll-pt-20 scroll-pb-16' }">
      <div class="flex flex-col">
        <HapticEventsListItem
          v-for="event in inFolder(null)"
          :key="event.id"
          :event="event"
          :current="event.id === current"
          :menu="eventMenu(event)"
          @open="emit('open', event.id)"
          @rename="emit('rename', event.id)" />

        <HapticEventsFolder
          v-for="folder in folders"
          :key="folder.id"
          class="first:mt-0"
          :folder="folder"
          :empty="!inFolder(folder.id).length"
          :renaming="renaming === folder.id"
          :open="!closed.has(folder.id)"
          @update:open="(open) => (open ? closed.delete(folder.id) : closed.add(folder.id))"
          @add="add(folder.id)"
          @start-rename="renaming = folder.id"
          @rename="(name) => renameFolder(folder, name)"
          @renamed="renaming = null"
          @remove="discardFolder(folder)">
          <HapticEventsListItem
            v-for="event in inFolder(folder.id)"
            :key="event.id"
            :event="event"
            :current="event.id === current"
            :menu="eventMenu(event)"
            @open="emit('open', event.id)"
            @rename="emit('rename', event.id)" />
        </HapticEventsFolder>

        <div
          class="blur-ends-pinned sticky bottom-4 mt-2 flex shrink-0 rounded-lg bg-ink/5 text-ink-2 first:mt-0">
          <button
            type="button"
            class="flex min-w-0 grow items-center gap-1.5 rounded-lg p-1 hover:bg-fill"
            @click="add(null)">
            <span class="grid size-8 shrink-0 place-items-center">
              <IconPlus class="size-6" />
            </span>
            <span class="grow truncate px-1 text-sm font-medium">New event</span>
          </button>
          <UITooltip text="New folder">
            <button
              type="button"
              aria-label="New folder"
              class="grid size-10 shrink-0 place-items-center rounded-lg hover:bg-fill"
              @click="addFolder">
              <IconFolderPlus class="size-4.5" />
            </button>
          </UITooltip>
        </div>
      </div>
    </UIScrollArea>
  </nav>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useHapticEvents } from "~/composables/useHapticEvents";
import { IconFolderPlus, IconPlus } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";

defineProps<{ current?: string; eventMenu: (event: HapticEvent) => MenuEntry[] }>();
const emit = defineEmits<{
  open: [id: string];
  rename: [id: string];
  add: [folder: string | null];
}>();

const { events, folders, createFolder, renameFolder, discardFolder } = useHapticEvents();
/** The events in a folder, or in none. */
const inFolder = (id: string | null) => events.value.filter((e) => (e.folder ?? null) === id);

const closed = reactive(new Set<string>());
/** The folder whose name is being edited in place. */
const renaming = ref<string | null>(null);

function add(folder: string | null) {
  if (folder) closed.delete(folder);
  emit("add", folder);
}

async function addFolder() {
  renaming.value = await createFolder();
}
</script>
