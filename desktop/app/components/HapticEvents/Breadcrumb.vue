<template>
  <div>
    <div class="flex h-8 min-w-0 items-center gap-1.5">
      <h1 class="flex min-w-0 flex-1 items-center gap-1.5 text-lg font-medium">
        <span class="shrink-0 text-ink-3">Haptic events</span>
        <IconCaretRight class="size-4 shrink-0 text-ink-3" />
        <InlineRename
          v-if="renaming"
          :key="event.id"
          class="max-w-64"
          :value="event.id"
          label="Event ID"
          :check="check"
          @problem="(now) => (problem = now)"
          @save="
            (id) => {
              renaming = false;
              change(event, { id });
            }
          "
          @cancel="renaming = false" />
        <UITooltip v-else text="Rename">
          <button
            type="button"
            :aria-label="`${event.id}, rename`"
            class="-mx-1 min-w-0 cursor-text truncate rounded-md px-1 hover:bg-fill"
            @click="renaming = true">
            {{ event.id }}
          </button>
        </UITooltip>
      </h1>
      <UIMenuButton :items="menuFor(event)" :label="`Actions for ${event.id}`" />
    </div>
    <p
      class="mt-1 min-h-4 text-xs"
      :class="renaming && problem ? 'text-danger' : 'text-ink-3'"
      aria-live="polite">
      <template v-if="renaming">
        {{ problem ?? "Apps send this ID, so update them if you change it." }}
      </template>
    </p>
  </div>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useHapticEvents } from "~/composables/useHapticEvents";
import { eventIdProblem } from "~/utils/haptics";
import { IconCaretRight } from "~/utils/icons";

const { event } = defineProps<{ event: HapticEvent }>();

const { events, renamingId, menuFor, change } = useHapticEvents();

const renaming = computed({
  get: () => renamingId.value === event.id,
  set: (on) => (renamingId.value = on ? event.id : null),
});
// The ID is kept between pages, so leaving mid-rename would open the name again on coming back.
onBeforeUnmount(() => (renamingId.value = null));

const problem = ref<string | null>(null);
watch(renaming, () => (problem.value = null));
const check = (id: string) =>
  eventIdProblem(
    id,
    events.value.map((e) => e.id),
    event.id,
  );
</script>
