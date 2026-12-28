<template>
  <section :aria-label="folder?.name ?? 'No folder'" class="mb-2">
    <UIContextMenu v-if="folder" :items="menu">
      <div class="flex h-8 items-center gap-1 rounded-lg pr-1 text-xs text-ink-2">
        <InlineRename
          v-if="renaming"
          :value="folder.name"
          label="Folder name"
          :maxlength="60"
          @save="
            (name) => {
              emit('renamed');
              emit('rename', name);
            }
          "
          @cancel="emit('renamed')" />
        <template v-else>
          <button
            type="button"
            :aria-expanded="open"
            class="flex h-7 min-w-0 flex-1 items-center gap-1 rounded-md px-1 text-left font-semibold hover:bg-fill"
            @click="open = !open">
            <component :is="open ? IconCaretDown : IconCaretRight" class="size-4 shrink-0" />
            <IconFolder class="size-4 shrink-0" />
            <span class="truncate" :title="folder.name">{{ folder.name }}</span>
            <span class="ml-auto pl-1 font-normal text-ink-3 tabular-nums">{{
              events.length
            }}</span>
          </button>
          <PopoverRoot v-model:open="moreOpen">
            <PopoverTrigger
              :aria-label="`Actions for ${folder.name}`"
              class="grid size-7 shrink-0 place-items-center rounded-md hover:bg-fill">
              <IconDotsThree class="size-4" />
            </PopoverTrigger>
            <UIPopoverContent :open="moreOpen" align="end" class="w-48 p-1">
              <button
                v-for="item in menu"
                :key="item.label"
                type="button"
                class="flex h-8 w-full items-center gap-2 rounded-lg px-2 text-left text-xs hover:bg-fill"
                :class="item.danger && 'text-danger'"
                @click="
                  moreOpen = false;
                  item.select();
                ">
                <component :is="item.icon" class="size-4" />{{ item.label }}
              </button>
            </UIPopoverContent>
          </PopoverRoot>
        </template>
      </div>
    </UIContextMenu>
    <h3 v-else-if="titled" class="px-2 py-2 text-xs font-semibold text-ink-2">No folder</h3>

    <div v-if="open || !folder" :class="folder && 'pl-3'">
      <UIContextMenu v-for="event in events" :key="event.id" :items="eventMenu(event)">
        <button
          type="button"
          :aria-current="event.id === current ? 'true' : undefined"
          class="mb-1 flex w-full flex-col gap-0.5 rounded-xl px-2 py-2 text-left"
          :class="
            event.id === current ? 'bg-field ring-1 ring-line ring-inset' : 'hover:bg-fill/60'
          "
          @click="emit('open', event.id)">
          <span class="w-full truncate text-[13px] font-medium" :title="event.id">{{
            event.id
          }}</span>
          <span class="w-full truncate text-xxs text-ink-3">{{
            waveformLabel(event.waveform)
          }}</span>
        </button>
      </UIContextMenu>
      <p v-if="folder && !events.length" class="px-2 py-1.5 text-xs text-ink-3">
        No events in this folder
      </p>
    </div>
  </section>
</template>

<script setup lang="ts">
import { PopoverRoot, PopoverTrigger } from "reka-ui";

import type { HapticEvent, HapticFolder } from "~/composables/useAgent";
import { waveformLabel } from "~/utils/haptics";
import {
  IconCaretDown,
  IconCaretRight,
  IconDotsThree,
  IconFolder,
  IconPencilSimple,
  IconPlus,
  IconTrash,
} from "~/utils/icons";
import type { MenuAction, MenuEntry } from "~/utils/menu";

/** Without a folder, it lists the events in none; `titled` heads them when there are folders to tell them from. */
const { folder, events } = defineProps<{
  folder?: HapticFolder;
  events: HapticEvent[];
  current?: string;
  renaming?: boolean;
  titled?: boolean;
  eventMenu: (event: HapticEvent) => MenuEntry[];
}>();
const emit = defineEmits<{
  open: [id: string];
  add: [];
  startRename: [];
  rename: [name: string];
  /** Renaming ended, whether or not the name changed. */
  renamed: [];
  remove: [];
}>();
const open = defineModel<boolean>("open", { default: true });
const moreOpen = ref(false);

const menu = computed<MenuAction[]>(() => [
  { label: "New event in folder", icon: IconPlus, select: () => emit("add") },
  // After the menu has closed and given focus back, which would otherwise end the rename at once.
  {
    label: "Rename folder",
    icon: IconPencilSimple,
    select: () => setTimeout(() => emit("startRename"), 200),
  },
  { label: "Delete folder", icon: IconTrash, danger: true, select: () => emit("remove") },
]);
</script>
