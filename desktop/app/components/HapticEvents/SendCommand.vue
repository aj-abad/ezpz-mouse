<template>
  <section aria-labelledby="send-event" class="flex flex-col gap-1">
    <div class="flex h-8 items-center justify-between gap-3">
      <h2 id="send-event" class="truncate text-xs font-medium text-ink-3">Send from another app</h2>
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
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { eventCommand } from "~/utils/haptics";

const { event } = defineProps<{ event: HapticEvent }>();

const { state } = useAgent();
const command = computed(() => (state.value ? eventCommand(state.value.command, event.id) : ""));
</script>
