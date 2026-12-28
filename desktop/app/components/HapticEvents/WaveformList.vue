<template>
  <section aria-labelledby="waveforms" class="flex min-h-0 flex-col">
    <h2 id="waveforms" class="flex h-8 shrink-0 items-center px-3 text-xs font-medium text-ink-3">
      Haptic
    </h2>
    <!-- Reaches into the page's margin, which keeps the scrollbar clear of the rows. -->
    <UIScrollArea
      ref="scroller"
      overlay
      class="-mt-2 -mr-3 min-h-0 flex-1"
      :viewport-attrs="{ class: 'fade-ends scroll-pt-4 scroll-pb-8', tabindex: -1 }"
      content-class="pt-4 pr-3 pb-8">
      <ul aria-labelledby="waveforms">
        <li v-for="(waveform, i) in waveforms" :key="waveform">
          <button
            type="button"
            data-waveform
            :aria-pressed="waveform === event.waveform"
            :tabindex="waveform === event.waveform ? 0 : -1"
            class="flex h-9 w-full items-center gap-3 rounded-lg px-3 text-left text-sm"
            :class="
              waveform === event.waveform
                ? 'bg-accent/12 ring-1 ring-accent/25 ring-inset'
                : 'text-ink-2 hover:bg-fill hover:text-ink'
            "
            @click="pick(waveform)"
            @keydown="(key) => onKey(key, i)">
            <span class="min-w-0 flex-1 truncate">{{ waveformLabel(waveform) }}</span>
            <HapticEventsPattern :waveform="waveform" small aria-hidden="true" />
          </button>
        </li>
      </ul>
    </UIScrollArea>
  </section>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useHapticEvents } from "~/composables/useHapticEvents";
import { waveformLabel } from "~/utils/haptics";

const { event } = defineProps<{ event: HapticEvent }>();

const { supported, hapticsOn, play, change } = useHapticEvents();

// One saved with another mouse stays listed, so the list always shows the choice.
const waveforms = computed(() =>
  supported.value.includes(event.waveform) ? supported.value : [...supported.value, event.waveform],
);

/** Chooses a waveform and plays it; the chosen one only plays again. */
function pick(waveform: string) {
  if (waveform !== event.waveform) void change(event, { waveform });
  if (hapticsOn.value) void play(waveform);
}

const scroller = useTemplateRef("scroller");
const rows = () => [
  ...(scroller.value?.viewport?.querySelectorAll<HTMLElement>("[data-waveform]") ?? []),
];

/** One row takes Tab; the arrow keys reach the rest. */
function onKey(key: KeyboardEvent, at: number) {
  const to = {
    ArrowDown: Math.min(at + 1, waveforms.value.length - 1),
    ArrowUp: Math.max(at - 1, 0),
    Home: 0,
    End: waveforms.value.length - 1,
  }[key.key];
  if (to === undefined) return;
  key.preventDefault();
  rows()[to]?.focus();
}

// Another event or undo can choose one out of view.
const reveal = () =>
  rows()[waveforms.value.indexOf(event.waveform)]?.scrollIntoView({ block: "nearest" });
onMounted(() => nextTick(reveal));
watch(() => event.waveform, reveal, { flush: "post" });
</script>
