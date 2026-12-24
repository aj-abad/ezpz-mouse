<template>
  <div class="flex flex-col gap-2">
    <form
      class="h-8 flex gap-1.5 ring-1 ring-inset ring-line rounded-lg focus-within:ring-ink"
      @submit.prevent="addTyped">
      <input
        v-model="typed"
        aria-label="Program file name"
        :placeholder="isMac ? 'adobe photoshop 2026' : 'photoshop.exe'"
        class="h-full min-w-0 flex-1 rounded-lg px-3 text-xs outline-none! placeholder:text-ink-3" />
      <div class="m-1">
        <UiButton size="sm" type="submit" :disabled="!typed.trim()" class="h-full">Add</UiButton>
      </div>
    </form>
    <button
      type="button"
      class="flex h-8 items-center gap-1.5 self-start rounded-lg px-1 text-xs font-medium text-ink-2 hover:text-ink"
      :aria-expanded="browsing"
      @click="toggleBrowse">
      Pick from open programs
      <IconCaretRight class="size-3.5 transition-transform" :class="browsing && 'rotate-90'" />
    </button>
    <UiScrollArea
      overlay
      v-if="browsing"
      class="h-40 rounded-lg ring-1 ring-line ring-inset"
      content-class="p-1">
      <p v-if="!running" class="px-2 py-3 text-xs text-ink-3">Looking for programs…</p>
      <p v-else-if="!running.length" class="px-2 py-3 text-xs text-ink-3">
        No other programs have a window open.
      </p>
      <button
        v-for="program in running ?? []"
        :key="program.id"
        type="button"
        :disabled="!!takenBy?.(program.id) || programs.includes(program.id)"
        class="flex h-8 w-full items-center gap-2 rounded-md px-2 text-left text-xs hover:bg-fill disabled:opacity-50 disabled:hover:bg-transparent"
        @click="emit('change', [...programs, program.id])">
        <span class="min-w-0 flex-1 truncate font-medium">{{ program.name }}</span>
        <span class="shrink-0 text-ink-3">{{
          programs.includes(program.id)
            ? "Added"
            : takenBy?.(program.id)
              ? `In ${takenBy(program.id)}`
              : program.id
        }}</span>
      </button>
    </UiScrollArea>
    <ul v-if="programs.length" class="flex flex-wrap gap-1.5" :aria-label="label">
      <li
        v-for="program in programs"
        :key="program"
        class="flex h-7 items-center gap-1 rounded-full bg-fill pr-1 pl-2.5 text-xs font-medium">
        {{ program }}
        <button
          type="button"
          :aria-label="`Remove ${program}`"
          class="grid size-5 place-items-center rounded-full text-ink-3 hover:bg-fill-strong hover:text-ink"
          @click="
            emit(
              'change',
              programs.filter((p) => p !== program),
            )
          ">
          <IconX class="size-3" />
        </button>
      </li>
    </ul>
  </div>
</template>

<script setup lang="ts">
import type { ProgramInfo } from "~/composables/useAgent";
import { reportFailure, useAgent } from "~/composables/useAgent";
import { IconCaretRight, IconX } from "~/utils/icons";

const { programs, takenBy } = defineProps<{
  programs: string[];
  /** Names the list of programs for screen readers. */
  label: string;
  /** The profile that already has a program, which then can't be picked. */
  takenBy?: (id: string) => string | undefined;
}>();
const emit = defineEmits<{ change: [programs: string[]] }>();
const { call } = useAgent();

const isMac = navigator.userAgent.includes("Mac");
const typed = ref("");
function addTyped() {
  // People type "Photoshop" as often as "photoshop.exe"; the executable's file name is what's matched.
  let id = typed.value.trim().toLowerCase().split(/[\\/]/).pop() ?? "";
  if (!id) return;
  if (!isMac && !id.includes(".")) id += ".exe";
  typed.value = "";
  if (!programs.includes(id)) emit("change", [...programs, id]);
}

const browsing = ref(false);
const running = ref<ProgramInfo[] | null>(null);
async function toggleBrowse() {
  browsing.value = !browsing.value;
  if (!browsing.value) return;
  running.value = null;
  try {
    running.value = await call<ProgramInfo[]>("listPrograms");
  } catch (error) {
    running.value = [];
    reportFailure(`Couldn't list the open programs: ${String(error)}`);
  }
}
</script>
