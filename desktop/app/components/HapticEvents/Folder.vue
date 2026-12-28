<template>
  <section :aria-label="folder.name" class="mt-3 flex flex-col">
    <UIContextMenu :items="menu">
      <div class="blur-ends-row group flex h-8 shrink-0 items-center text-ink-3">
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
            class="flex h-8 min-w-0 flex-1 items-center gap-1 rounded-lg pr-2 pl-3 text-left text-xs font-medium hover:text-ink"
            @click="open = !open">
            <span class="truncate" :title="folder.name">{{ folder.name }}</span>
            <IconCaretRight
              class="size-4 shrink-0 transition-transform duration-100"
              :class="open && 'rotate-90'" />
          </button>
          <UIMenuButton
            :items="menu"
            :label="`Actions for ${folder.name}`"
            class="folder-menu opacity-0 group-hover:opacity-100 focus-visible:opacity-100" />
        </template>
      </div>
    </UIContextMenu>
    <template v-if="open">
      <slot />
      <p v-if="empty" class="blur-ends-row flex h-10 shrink-0 items-center px-3 text-sm text-ink-3">
        No events
      </p>
    </template>
  </section>
</template>

<script setup lang="ts">
import type { HapticFolder } from "~/composables/useAgent";
import { IconCaretRight, IconPencilSimple, IconPlus, IconTrash } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";

/** The slot is its events. */
defineProps<{ folder: HapticFolder; empty: boolean; renaming: boolean }>();
const emit = defineEmits<{
  add: [];
  startRename: [];
  rename: [name: string];
  /** Renaming ended, whether or not the name changed. */
  renamed: [];
  remove: [];
}>();
const open = defineModel<boolean>("open", { required: true });

const menu: MenuEntry[] = [
  { label: "New event in folder", icon: IconPlus, select: () => emit("add") },
  { label: "Rename", icon: IconPencilSimple, select: () => emit("startRename") },
  "separator",
  { label: "Delete folder", icon: IconTrash, danger: true, select: () => emit("remove") },
];
</script>

<style scoped>
/* The menu button passes its class on to a trigger that isn't its root. */
:deep(.folder-menu[data-state="open"]) {
  @apply opacity-100;
}
</style>
