<template>
  <div class="flex h-full min-w-0 gap-3">
    <LayoutPageActions><SharedBadge /></LayoutPageActions>
    <section
      aria-label="Gesture presets"
      class="flex w-44 shrink-0 flex-col rounded-2xl bg-panel p-2">
      <div class="flex items-center justify-between px-2 py-2">
        <h2 class="text-xs font-semibold text-ink-2">Presets</h2>
        <span class="text-xxs text-ink-3">{{ cards.length }}</span>
      </div>
      <UIScrollArea class="min-h-0 flex-1">
        <button
          v-for="card in cards"
          :key="card.preset.id"
          type="button"
          :aria-current="card.preset.id === preset?.id ? 'true' : undefined"
          class="mb-1 flex w-full items-start gap-2 rounded-xl px-2 py-2.5 text-left"
          :class="
            card.preset.id === preset?.id
              ? 'bg-field ring-1 ring-line ring-inset'
              : 'hover:bg-fill/60'
          "
          @click="openId = card.preset.id">
          <PresetCompass :preset="card.preset" :size="28" class="mt-0.5 shrink-0" />
          <span class="flex min-w-0 flex-1 flex-col gap-0.5">
            <span class="truncate text-caption font-medium">{{ card.preset.name }}</span>
            <span class="text-xxs text-ink-3"
              >{{ card.tag }}{{ card.used ? ` · ${card.used}` : "" }}</span
            >
          </span>
        </button>
      </UIScrollArea>
      <button
        type="button"
        class="mt-2 flex h-9 shrink-0 items-center justify-center gap-1.5 rounded-xl border border-dashed border-fill-strong text-xs font-medium text-ink-2 hover:bg-fill"
        @click="createNew">
        <IconPlus class="size-3.5" /> New preset
      </button>
    </section>

    <section
      v-if="preset && draft"
      :aria-label="preset.name"
      class="flex min-w-0 flex-1 flex-col overflow-hidden rounded-2xl border border-line bg-panel">
      <header class="flex shrink-0 items-center gap-2 border-b border-line px-5 py-3">
        <div class="min-w-0 flex-1">
          <h2 v-if="isBuiltIn" class="text-base font-semibold">{{ preset.name }}</h2>
          <input
            v-else
            :value="preset.name"
            aria-label="Preset name"
            maxlength="60"
            class="-ml-1.5 w-full rounded-md bg-transparent px-1.5 text-base font-semibold outline-none hover:ring-1 hover:ring-line focus:ring-1 focus:ring-accent"
            @change="rename" />
          <p class="mt-0.5 truncate text-xxs text-ink-3">
            {{ countsText(draft) }} · {{ uses.length }} {{ uses.length === 1 ? "use" : "uses" }} ·
            {{ unfinished ? "Unfinished changes" : "Changes save automatically" }}
          </p>
        </div>
        <UIButton
          variant="ghost"
          size="sm"
          class="px-2.5! text-xs!"
          :disabled="!!unfinished"
          @click="duplicate"
          >Duplicate</UIButton
        >
        <UIButton
          v-if="isBuiltIn"
          variant="ghost"
          size="sm"
          class="px-2.5! text-xs!"
          :disabled="!isChanged"
          @click="presets.discard(preset)"
          >Reset</UIButton
        >
        <UIButton v-else variant="ghost" size="sm" class="px-2.5! text-xs!" @click="askDelete"
          >Delete</UIButton
        >
      </header>

      <div class="gesture-workspace min-h-0 flex-1 overflow-hidden">
        <UIScrollArea content-class="flex flex-col gap-3 px-5 py-4">
          <h3 class="text-xs font-medium text-ink-2">Clicks</h3>
          <GestureClicks :preset="draft" :selected="selected" @select="select" />
          <h3 class="text-xs font-medium text-ink-2">Mouse movement</h3>
          <GestureMap
            :preset="draft"
            :selected="isClick(selected) ? null : selected"
            @select="select" />
          <p class="text-center text-xxs leading-relaxed text-ink-3">
            Hold the button, then move the mouse.
          </p>

          <details class="border-t border-line pt-3">
            <summary class="cursor-pointer text-xs font-medium text-ink-2">
              {{
                uses.length
                  ? `Used by ${uses.length} ${uses.length === 1 ? "control" : "controls"}`
                  : "How to use this preset"
              }}
            </summary>
            <ul v-if="uses.length" class="mt-2 flex flex-col gap-1 text-xs text-ink-3">
              <li v-for="use in uses" :key="use">{{ use }}</li>
            </ul>
            <p class="mt-2 text-xs leading-relaxed text-ink-3">
              {{
                uses.length
                  ? "Editing this shared preset updates every control listed above."
                  : "In Profiles, select a button and choose Gestures, then this preset."
              }}
            </p>
            <button
              type="button"
              class="mt-2 text-xs font-medium text-ink hover:underline"
              @click="goTo('profiles')">
              Go to Profiles →
            </button>
          </details>
        </UIScrollArea>

        <UIScrollArea class="border-l border-line" content-class="px-5 py-4">
          <GestureMoveEditor :preset="draft" :trigger="selected" @change="setAction" />
        </UIScrollArea>
      </div>
      <footer
        class="flex h-12 shrink-0 items-center border-t border-line px-5 text-xs"
        :class="unfinished ? 'text-warn' : 'text-ink-3'"
        role="status">
        <p class="line-clamp-2">
          {{
            unfinished
              ? `Choose an action for ${unfinished} to save. Assigned buttons keep the last saved version until then.`
              : note || "Changes update every control that uses this preset."
          }}
        </p>
      </footer>
      <DialogRoot v-model:open="confirming"
        ><DialogPortal
          ><DialogOverlay class="fixed inset-0 z-50 bg-black/25" /><DialogContent
            class="fixed top-1/2 left-1/2 z-50 w-90 -translate-x-1/2 -translate-y-1/2 rounded-2xl bg-field p-5 shadow-xl ring-1 ring-line"
            ><DialogTitle class="text-base font-semibold">Delete “{{ preset.name }}”?</DialogTitle
            ><DialogDescription class="mt-2 text-sm leading-relaxed text-ink-3"
              >{{ uses.join(" and ") }}
              {{
                uses.length === 1 ? "goes back to its default" : "go back to their defaults"
              }}.</DialogDescription
            >
            <div class="mt-5 flex justify-end gap-2">
              <UIButton variant="secondary" size="sm" @click="confirming = false">Cancel</UIButton
              ><UIButton size="sm" @click="deletePreset">Delete preset</UIButton>
            </div></DialogContent
          ></DialogPortal
        ></DialogRoot
      >
    </section>
  </div>
</template>

<script setup lang="ts">
import {
  DialogContent,
  DialogDescription,
  DialogOverlay,
  DialogPortal,
  DialogRoot,
  DialogTitle,
} from "reka-ui";

import type { ButtonAction, GesturePreset } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useGesturePresets } from "~/composables/useGesturePresets";
import { usePage } from "~/composables/usePage";
import { hasAction } from "~/utils/actions";
import type { PresetTrigger } from "~/utils/gestures";
import {
  canonical,
  CLICKS,
  complete,
  countsText,
  DIRECTIONS,
  isClick,
  TRIGGER_LABELS,
} from "~/utils/gestures";
import { IconPlus } from "~/utils/icons";

definePageMeta({
  title: "Gestures",
  description: "Turn clicks and held movements into actions.",
});

const { openPreset: openId, goTo } = usePage();
const { lastClick, lastGesture, state } = useAgent();
const presets = useGesturePresets();
const preset = computed(() => presets.find(openId.value) ?? presets.presets.value[0]);
const isBuiltIn = computed(() => !!preset.value && !!presets.builtIn(preset.value.id));
const isChanged = computed(() => !!preset.value && presets.changed(preset.value));
const uses = computed(() => (preset.value ? presets.usedBy(preset.value.id) : []));
const cards = computed(() =>
  presets.presets.value.map((p) => {
    const count = presets.usedBy(p.id).length;
    return {
      preset: p,
      tag: presets.builtIn(p.id)
        ? presets.changed(p)
          ? "Built-in, edited"
          : "Built-in"
        : "Custom",
      used: count ? `${count} ${count === 1 ? "use" : "uses"}` : "",
    };
  }),
);

const draft = ref<GesturePreset | null>(null);
const note = ref("");
const confirming = ref(false);
const selected = ref<PresetTrigger>("up");
const copy = (p: GesturePreset): GesturePreset => JSON.parse(JSON.stringify(p));
function resetDraft() {
  draft.value = preset.value ? copy(preset.value) : null;
}
watch(() => canonical(preset.value ?? null), resetDraft, { immediate: true });
watch(
  () => preset.value?.id,
  () => {
    note.value = "";
    confirming.value = false;
    selected.value = "up";
  },
);

const unfinished = computed(() => {
  const d = draft.value;
  const trigger = d && [...CLICKS, ...DIRECTIONS].find((t) => d[t] && !complete(d[t]));
  return trigger ? TRIGGER_LABELS[trigger].toLowerCase() : null;
});
watch(
  () => canonical(draft.value),
  async (now) => {
    const d = draft.value;
    if (!d || unfinished.value || now === canonical(preset.value ?? null)) return;
    if (!(await presets.change(d))) resetDraft();
  },
);

function select(trigger: PresetTrigger) {
  selected.value = trigger;
  note.value = "";
}
function setAction(trigger: PresetTrigger, action: ButtonAction | null) {
  const next = { ...draft.value!, [trigger]: action };
  // A triple click needs a double one before it, and "nothing" on either is the same as not having it.
  if (!hasAction(next.doubleClick)) next.doubleClick = next.tripleClick = null;
  if (!hasAction(next.tripleClick)) next.tripleClick = null;
  draft.value = next;
  selected.value = trigger;
}
function rename(event: Event) {
  const input = event.target as HTMLInputElement;
  const name = input.value.trim();
  if (name) draft.value = { ...draft.value!, name };
  else input.value = draft.value!.name;
}
async function createNew() {
  const id = await presets.create(presets.blank());
  if (id) openId.value = id;
}
async function duplicate() {
  const { id: _, ...rest } = draft.value!;
  const id = await presets.create({ ...rest, name: `${rest.name} copy` });
  if (id) openId.value = id;
}
function askDelete() {
  if (uses.value.length) confirming.value = true;
  else void deletePreset();
}
async function deletePreset() {
  if (await presets.discard(preset.value!)) openId.value = null;
}
/** Shows what the mouse just ran, if it's one of this preset's. */
function follow(button: string | null, trigger: PresetTrigger) {
  const follows = state.value?.presetUses.some(
    (use) =>
      use.preset === preset.value?.id &&
      use.profile === state.value?.activeProfile &&
      use.button === button,
  );
  if (follows) selected.value = trigger;
}
watch(lastGesture, (gesture) => gesture && follow(gesture.button, gesture.direction));
watch(lastClick, (click) => click && follow(click.button, CLICKS[click.count - 1] ?? "click"));
</script>

<style scoped>
.gesture-workspace {
  display: grid;
  grid-template-columns: minmax(0, 1.05fr) minmax(0, 1fr);
  grid-template-rows: minmax(0, 1fr);
}
</style>
