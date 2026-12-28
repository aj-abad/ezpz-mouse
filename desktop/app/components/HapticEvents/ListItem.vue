<template>
  <UIContextMenu :items="menu">
    <button
      type="button"
      :aria-current="current ? 'true' : undefined"
      :title="`${event.id} · ${waveformLabel(event.waveform)}`"
      class="blur-ends-row flex h-10 w-full shrink-0 items-center rounded-lg px-3 text-left"
      :class="
        current
          ? 'bg-accent/12 text-ink ring-1 ring-accent/25 ring-inset'
          : 'text-ink-2 hover:bg-fill hover:text-ink'
      "
      @click="emit('open')"
      @dblclick="emit('rename')"
      @keydown.f2.prevent="emit('rename')">
      <span class="truncate text-sm font-medium">{{ event.id }}</span>
    </button>
  </UIContextMenu>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { waveformLabel } from "~/utils/haptics";
import type { MenuEntry } from "~/utils/menu";

defineProps<{ event: HapticEvent; current: boolean; menu: MenuEntry[] }>();
const emit = defineEmits<{ open: []; rename: [] }>();
</script>
