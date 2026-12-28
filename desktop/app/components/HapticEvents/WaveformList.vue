<template>
  <!-- Reaches into the page's margin, which keeps the scrollbar clear of the rows. -->
  <UIScrollArea
    ref="scroller"
    overlay
    class="-mt-2 -mr-3 min-h-0 flex-1"
    :viewport-attrs="{ class: 'fade-ends scroll-pt-4 scroll-pb-8', tabindex: -1 }"
    content-class="pt-4 pr-3 pb-8">
    <ul aria-label="Haptic">
      <li v-for="(waveform, i) in waveforms" :key="waveform">
        <button
          type="button"
          data-waveform
          :aria-pressed="waveform === selected"
          :tabindex="waveform === selected ? 0 : -1"
          class="flex h-9 w-full items-center gap-3 rounded-lg px-3 text-left text-sm"
          :class="
            waveform === selected
              ? 'bg-accent/12 ring-1 ring-accent/25 ring-inset'
              : 'text-ink-2 hover:bg-fill hover:text-ink'
          "
          @click="emit('pick', waveform)"
          @keydown="(event) => onKey(event, i)">
          <span class="min-w-0 flex-1 truncate">{{ waveformLabel(waveform) }}</span>
          <HapticEventsPattern :waveform="waveform" small aria-hidden="true" />
        </button>
      </li>
    </ul>
  </UIScrollArea>
</template>

<script setup lang="ts">
import { waveformLabel } from "~/utils/haptics";

/** `selected` is always one of `waveforms`. */
const { waveforms, selected } = defineProps<{ waveforms: string[]; selected: string }>();
/** Comes for the selected one too, which plays it again. */
const emit = defineEmits<{ pick: [waveform: string] }>();

const scroller = useTemplateRef("scroller");
const rows = () => [
  ...(scroller.value?.viewport?.querySelectorAll<HTMLElement>("[data-waveform]") ?? []),
];

/** One row takes Tab; the arrow keys reach the rest. */
function onKey(event: KeyboardEvent, at: number) {
  const to = {
    ArrowDown: Math.min(at + 1, waveforms.length - 1),
    ArrowUp: Math.max(at - 1, 0),
    Home: 0,
    End: waveforms.length - 1,
  }[event.key];
  if (to === undefined) return;
  event.preventDefault();
  rows()[to]?.focus();
}

// Another event or undo can choose one out of view.
const reveal = () => rows()[waveforms.indexOf(selected)]?.scrollIntoView({ block: "nearest" });
onMounted(() => nextTick(reveal));
watch(() => selected, reveal, { flush: "post" });
</script>
