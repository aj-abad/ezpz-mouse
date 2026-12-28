<template>
  <section
    :aria-label="event.id"
    class="flex min-w-0 flex-1 flex-col overflow-hidden rounded-2xl border border-line bg-panel">
    <header class="flex h-15 shrink-0 items-center gap-2 border-b border-line px-5">
      <h2 class="min-w-0 flex-1 truncate text-base font-semibold" :title="event.id">
        {{ event.id }}
      </h2>
      <UiButton variant="ghost" size="sm" @click="emit('remove')">Delete</UiButton>
    </header>

    <UiScrollArea class="min-h-0 flex-1" content-class="flex flex-col gap-6 px-5 py-4">
      <div class="flex max-w-120 flex-col gap-4">
        <div>
          <label :for="`${uid}-id`" class="mb-1.5 block text-sm font-medium">Event ID</label>
          <input
            :id="`${uid}-id`"
            ref="idField"
            v-model="id"
            spellcheck="false"
            autocapitalize="off"
            autocomplete="off"
            :aria-invalid="!!problem"
            :aria-describedby="`${uid}-help`"
            class="h-10 w-full rounded-lg bg-field px-3 font-mono text-sm ring-1 ring-inset"
            :class="problem ? 'ring-danger' : 'ring-line hover:ring-fill-strong'"
            @keydown.enter="idField?.blur()"
            @keydown.escape="id = event.id"
            @blur="saveId" />
          <p
            :id="`${uid}-help`"
            class="mt-1.5 min-h-8 text-xs"
            :class="problem ? 'text-danger' : 'text-ink-3'"
            aria-live="polite">
            {{ problem ?? "Apps send this ID. If you rename it, update those apps too." }}
          </p>
        </div>

        <div>
          <p class="mb-1.5 text-sm font-medium">Haptic</p>
          <div class="flex items-center gap-2">
            <div class="min-w-0 flex-1">
              <UiSelect v-model="waveform" label="Haptic" :options="waveforms" />
            </div>
            <UiButton variant="secondary" :disabled="!hapticsOn" @click="play(event.waveform)">
              <IconPlay filled class="size-4" /> Test
            </UiButton>
          </div>
          <p v-if="!hapticsOn" class="mt-1.5 text-xs text-warn">
            Haptic feedback is off, so events won't play. Turn it on in Profiles.
          </p>
        </div>

        <div>
          <p class="mb-1.5 text-sm font-medium">Folder</p>
          <UiSelect v-model="folder" label="Folder" :options="folderOptions" />
        </div>
      </div>

      <div class="flex max-w-120 flex-col gap-3 border-t border-line pt-4">
        <h3 class="text-sm font-medium">Send from another app</h3>
        <code
          class="block rounded-lg bg-field px-3 py-2.5 font-mono text-xs leading-5 break-all ring-1 ring-line ring-inset select-text"
          >{{ command }}</code
        >
        <div class="flex flex-wrap gap-2">
          <CopyButton :text="command" label="Copy command" what="command" />
          <CopyButton :text="hook" label="Copy Claude Code hook" what="Claude Code hook" />
        </div>
        <CommandPathSwitch class="mt-2 text-sm" />
      </div>
    </UiScrollArea>
  </section>
</template>

<script setup lang="ts">
import type { AgentState, HapticEvent } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { claudeCodeHook, eventCommand, eventIdProblem, waveformLabel } from "~/utils/haptics";
import { IconPlay } from "~/utils/icons";

const { event, state } = defineProps<{ event: HapticEvent; state: AgentState }>();
const emit = defineEmits<{ change: [more: Partial<HapticEvent>]; remove: [] }>();
const { attempt } = useAgent();
const uid = useId();

const id = ref(event.id);
watch(
  () => event.id,
  (now) => (id.value = now),
);
const problem = computed(() =>
  eventIdProblem(
    id.value.trim(),
    state.hapticEvents.map((e) => e.id),
    event.id,
  ),
);
function saveId() {
  const next = id.value.trim();
  if (!problem.value && next !== event.id) emit("change", { id: next });
}

const hapticsOn = computed(() => !!state.device?.haptics.enabled);
const play = (name: string) =>
  attempt("playHaptic", { waveform: name }, "Couldn't play the haptic");

const waveforms = computed(() => {
  const supported = state.device?.haptics.waveforms ?? [];
  // One saved with another mouse stays listed, so the field isn't blank.
  const all = supported.includes(event.waveform) ? supported : [...supported, event.waveform];
  return all.map((value) => ({ value, label: waveformLabel(value) }));
});
const waveform = computed({
  get: () => event.waveform,
  set: (next) => {
    emit("change", { waveform: next });
    if (hapticsOn.value) void play(next);
  },
});

// The select has no value for "nothing chosen".
const NO_FOLDER = "none:";
const folderOptions = computed(() => [
  { value: NO_FOLDER, label: "No folder" },
  ...state.hapticFolders.map((f) => ({ value: f.id, label: f.name })),
]);
const folder = computed({
  get: () => event.folder ?? NO_FOLDER,
  set: (next) => emit("change", { folder: next === NO_FOLDER ? null : next }),
});

const command = computed(() => eventCommand(state.command, event.id));
const hook = computed(() => claudeCodeHook(state.command, event.id));

const idField = useTemplateRef("idField");
defineExpose({
  editId() {
    idField.value?.focus();
    idField.value?.select();
  },
});
</script>
