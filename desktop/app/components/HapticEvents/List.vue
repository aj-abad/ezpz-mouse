<template>
  <!-- Laid out as the profile list is, and isolated so its rows stay under the nav they scroll behind. -->
  <UIScrollArea
    overlay
    class="event-list isolate"
    content-class="px-5 pt-20 pb-4"
    :viewport-attrs="{ class: 'blur-ends scroll-pt-20 scroll-pb-16' }">
    <nav aria-label="Haptic events" class="flex flex-col">
      <HapticEventsListItem
        v-for="event in inFolder(null)"
        :key="event.id"
        :event="event"
        :current="event.id === current?.id"
        :menu="menuFor(event)"
        @open="openId = event.id"
        @rename="startRename(event.id)" />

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
          :current="event.id === current?.id"
          :menu="menuFor(event)"
          @open="openId = event.id"
          @rename="startRename(event.id)" />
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
    </nav>
  </UIScrollArea>
</template>

<script setup lang="ts">
import { useHapticEvents } from "~/composables/useHapticEvents";
import { IconFolderPlus, IconPlus } from "~/utils/icons";

const {
  events,
  folders,
  current,
  openId,
  startRename,
  menuFor,
  create,
  createFolder,
  renameFolder,
  discardFolder,
} = useHapticEvents();
/** The events in a folder, or in none. */
const inFolder = (id: string | null) => events.value.filter((e) => (e.folder ?? null) === id);

const closed = reactive(new Set<string>());
/** The folder whose name is being edited in place. */
const renaming = ref<string | null>(null);

function add(folder: string | null) {
  if (folder) closed.delete(folder);
  void create(folder);
}

async function addFolder() {
  renaming.value = await createFolder();
}
</script>

<style lang="postcss" scoped>
/* Keeps the scrollbar clear of the nav the rows scroll behind. */
.event-list > :deep(.ui-scrollbar) {
  margin-top: 5rem;
  margin-bottom: 1rem;
}
</style>
