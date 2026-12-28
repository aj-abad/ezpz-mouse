<template>
  <div class="flex min-h-0 flex-1 flex-col">
    <label
      class="flex h-10 shrink-0 items-center gap-2 rounded-lg bg-field px-3 ring-1 ring-line ring-inset focus-within:ring-ink">
      <IconMagnifyingGlass class="size-4 shrink-0 text-ink-3" />
      <input
        v-model="query"
        type="text"
        placeholder="Search actions"
        :aria-label="`${label}: search actions`"
        spellcheck="false"
        autocomplete="off"
        class="h-full min-w-0 flex-1 bg-transparent text-sm outline-none! placeholder:text-ink-3"
        @keydown.down.prevent="focusRow(0)"
        @keydown.enter.prevent="query && first && pick(first)"
        @keydown.esc="clear" />
    </label>
    <!-- Reaches into the page's margin, which keeps the scrollbar clear of the rows. -->
    <UIScrollArea
      ref="scroller"
      overlay
      class="-mr-3 min-h-0 flex-1"
      :viewport-attrs="{ class: 'fade-ends action-list-viewport', tabindex: -1 }"
      content-class="flex flex-col gap-3 pt-4 pr-3 pb-8">
      <section v-for="group in groups" :key="group.name" :aria-label="group.name">
        <h3 class="px-3 pb-1 text-xs font-medium text-ink-3">{{ group.name }}</h3>
        <ul>
          <!-- The chosen row and its settings read as one block. -->
          <li
            v-for="choice in group.choices"
            :key="choice.id"
            class="rounded-lg"
            :class="
              choice.id === modelValue
                ? 'bg-accent/12 ring-1 ring-accent/25 ring-inset'
                : 'text-ink-2 hover:bg-fill hover:text-ink'
            ">
            <button
              type="button"
              data-choice
              :aria-pressed="choice.id === modelValue"
              :tabindex="choice.id === tabStop ? 0 : -1"
              class="flex h-9 w-full items-center gap-3 rounded-lg px-3 text-left text-sm"
              @click="pick(choice.id)"
              @keydown="onRowKey">
              <span class="min-w-0 flex-1 truncate">{{ choice.label }}</span>
              <span v-if="choice.hint" class="shrink-0 text-xs text-ink-3">{{ choice.hint }}</span>
            </button>
            <!-- Hidden while empty, so a choice without settings is just its row. -->
            <div
              v-if="choice.id === modelValue"
              class="choice-settings flex flex-col gap-2 px-3 pt-1 pb-3">
              <slot />
            </div>
          </li>
        </ul>
      </section>
      <p v-if="!groups.length" class="px-3 py-6 text-center text-sm text-ink-3">
        No actions match “{{ query }}”
      </p>
    </UIScrollArea>
  </div>
</template>

<script setup lang="ts">
import { useEventListener } from "@vueuse/core";

import type { ActionChoiceProps } from "~/composables/useActionChoices";
import { needsKeys, useActionChoices } from "~/composables/useActionChoices";
import { IconMagnifyingGlass } from "~/utils/icons";

/** Picks an action from a list in the page, with the chosen one's settings, the default slot, under its row. */
const {
  modelValue,
  label,
  allowHold = true,
  defaultLabel,
  inheritLabel,
  profiles = false,
  currentName,
} = defineProps<ActionChoiceProps>();
const emit = defineEmits<{
  /** For a Shortcut, its name comes along, so the action can say it without looking it up. */
  "update:modelValue": [id: string, name?: string];
  /** A custom choice was picked and needs its keys, whose field is in the page by now. */
  record: [];
}>();

const { query, groups, nameOf, refreshShortcuts } = useActionChoices(() => ({
  modelValue,
  label,
  allowHold,
  defaultLabel,
  inheritLabel,
  profiles,
  currentName,
}));
onMounted(refreshShortcuts);
useEventListener("focus", refreshShortcuts);

const ids = computed(() => groups.value.flatMap((group) => group.choices.map((c) => c.id)));
const first = computed(() => ids.value[0]);
/** One row takes Tab; the arrow keys reach the rest. */
const tabStop = computed(() => (ids.value.includes(modelValue) ? modelValue : first.value));

const scroller = useTemplateRef("scroller");
const viewport = () => scroller.value?.viewport;
const rows = () => [...(viewport()?.querySelectorAll<HTMLElement>("[data-choice]") ?? [])];
const rowOf = (id: string) => rows()[ids.value.indexOf(id)];

function focusRow(index: number) {
  rows()
    .at(Math.min(index, ids.value.length - 1))
    ?.focus();
}

function onRowKey(event: KeyboardEvent) {
  const at = rows().indexOf(event.currentTarget as HTMLElement);
  const to = {
    ArrowDown: at + 1,
    ArrowUp: Math.max(at - 1, 0),
    Home: 0,
    End: ids.value.length - 1,
  }[event.key];
  if (to === undefined) return;
  event.preventDefault();
  focusRow(to);
}

/** Escape empties the search before it closes the panel. */
function clear(event: KeyboardEvent) {
  if (!query.value) return;
  event.preventDefault();
  query.value = "";
}

/** Brings the chosen row to the upper part of the list, unless it's already in view. */
function reveal() {
  const view = viewport()?.getBoundingClientRect();
  const row = rowOf(modelValue)?.getBoundingClientRect();
  if (!view || !row) return;
  if (row.top < view.top + 16 || row.bottom > view.bottom - 32)
    viewport()!.scrollTop += row.top - view.top - view.height / 3;
}
onMounted(() => nextTick(reveal));

let picking = false;
async function pick(id: string) {
  if (id === "noShortcuts") return;
  const before = rowOf(id)?.getBoundingClientRect().top;
  picking = true;
  emit("update:modelValue", id, nameOf(id));
  await nextTick();
  picking = false;
  // The last choice's settings close above this row, which would otherwise slide out from under the pointer.
  const after = rowOf(id)?.getBoundingClientRect().top;
  if (before !== undefined && after !== undefined) viewport()!.scrollTop += after - before;
  if (needsKeys(id)) emit("record");
}

// Undo, a reset or another profile can choose something out of view.
watch(
  () => modelValue,
  () => picking || reveal(),
  { flush: "post" },
);
watch(query, (now) => (now ? viewport()?.scrollTo({ top: 0 }) : reveal()), { flush: "post" });
</script>

<style lang="postcss" scoped>
:deep(.action-list-viewport) {
  overflow-anchor: none;
}
.choice-settings:not(:has(> :not(:empty))) {
  display: none;
}
</style>
