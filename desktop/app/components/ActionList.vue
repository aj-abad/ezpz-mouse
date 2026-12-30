<template>
  <div class="flex min-h-0 flex-1 flex-col">
    <!-- What's assigned and its settings stay in view, whatever the list below shows. -->
    <section
      aria-label="Assigned now"
      class="mb-4 flex shrink-0 flex-col gap-3 rounded-xl bg-fill p-3">
      <div class="flex items-center gap-3">
        <span
          class="grid size-10 shrink-0 place-items-center rounded-lg bg-accent/20 text-accent"
          aria-hidden="true">
          <component :is="iconOf(modelValue, current.group)" class="size-5" />
        </span>
        <div class="min-w-0">
          <p class="truncate text-base font-medium" :title="current.label">{{ current.label }}</p>
          <p class="truncate text-xs text-ink-2">{{ kind }}</p>
        </div>
      </div>
      <!-- Hidden while empty, so a choice without settings is just its name. -->
      <div class="choice-settings flex flex-col gap-2">
        <slot />
      </div>
      <!-- Always in the page, since a status that arrives with its text isn't read out. -->
      <p role="status" :class="notice ? 'text-xs leading-relaxed text-warn' : 'sr-only'">
        {{ notice }}
      </p>
    </section>

    <div
      class="flex h-10 shrink-0 items-center gap-2 rounded-lg bg-field pr-1.5 pl-3 ring-1 ring-line ring-inset focus-within:ring-ink">
      <IconMagnifyingGlass class="size-4 shrink-0 text-ink-3" />
      <input
        ref="search"
        v-model="query"
        type="text"
        role="searchbox"
        placeholder="Search actions"
        :aria-label="`${label}: search actions`"
        spellcheck="false"
        autocomplete="off"
        class="h-full min-w-0 flex-1 bg-transparent text-sm outline-none! placeholder:text-ink-3"
        @focus="searchFocused = true"
        @blur="searchFocused = false"
        @keydown.down.prevent="focusRow(0)"
        @keydown.enter.prevent="searching && first && press(first)"
        @keydown.esc="onSearchEscape" />
      <button
        v-if="query"
        type="button"
        aria-label="Clear search"
        title="Clear search"
        class="grid size-7 shrink-0 place-items-center rounded-md text-ink-3 hover:bg-fill hover:text-ink"
        @click="clearSearch">
        <IconX class="size-4" />
      </button>
    </div>
    <p role="status" class="sr-only">{{ resultCount }}</p>

    <!-- Reaches into the page's margin, which keeps the scrollbar clear of the rows. -->
    <UIScrollArea
      ref="scroller"
      overlay
      class="-mr-3 min-h-0 flex-1"
      :viewport-attrs="{ class: 'fade-ends action-list-viewport', tabindex: -1 }"
      content-class="pt-4 pr-3 pb-8">
      <ul>
        <li
          v-for="row in rows"
          :key="row.key"
          :class="row.divided && 'mt-2 border-t border-line pt-2'">
          <h3
            v-if="row.kind === 'title'"
            class="px-3 pt-3 pb-1 text-xs font-medium text-ink-3"
            :class="row.key === rows[0]?.key && 'pt-0!'">
            {{ row.label }}
          </h3>
          <button
            v-else
            type="button"
            :data-row="row.key"
            :aria-pressed="row.choice && row.choice.id === modelValue"
            :aria-expanded="row.kind === 'group' ? openGroups.has(row.group) : undefined"
            :aria-disabled="row.choice?.id === NO_SHORTCUTS || undefined"
            :tabindex="row.key === tabStop ? 0 : -1"
            class="relative flex h-9 w-full items-center gap-2.5 rounded-lg pr-9 text-left text-sm"
            :class="[
              row.nested ? 'pl-15.5' : searching ? 'pl-3' : 'pl-2',
              row.choice?.id === NO_SHORTCUTS
                ? 'text-ink-3'
                : 'hover:bg-fill active:bg-fill-strong',
              searching && searchFocused && row.key === first?.key && 'bg-fill',
            ]"
            @focus="focused = row.key"
            @click="press(row)"
            @keydown="onRowKey($event, row)">
            <template v-if="!row.nested && !searching">
              <span class="grid size-4 shrink-0 place-items-center">
                <IconCaretRight
                  v-if="row.kind === 'group'"
                  class="size-4 text-ink-3 transition-transform duration-150 motion-reduce:transition-none"
                  :class="openGroups.has(row.group) && 'rotate-90'" />
              </span>
              <component
                :is="iconOf(row.choice?.id, row.group)"
                class="size-4.5 shrink-0 text-ink-2" />
            </template>
            <span class="min-w-0 flex-1 truncate" :title="row.label">{{ row.label }}</span>
            <span v-if="row.hint" class="max-w-1/2 shrink-0 truncate text-xs text-ink-3">
              <span v-if="row.current" class="sr-only">Assigned: </span>{{ row.hint }}
            </span>
            <IconCheck
              v-if="row.current || row.choice?.id === modelValue"
              class="absolute right-3 size-4 text-accent" />
          </button>
        </li>
      </ul>
      <div v-if="!rows.length" class="flex flex-col items-center gap-3 px-3 py-6 text-center">
        <p class="max-w-full text-sm wrap-break-word text-ink-3">No actions match “{{ query }}”</p>
        <UIButton size="sm" variant="secondary" @click="pick('shortcut')">
          Record a keyboard shortcut
        </UIButton>
      </div>
    </UIScrollArea>
  </div>
</template>

<script setup lang="ts">
import { useEventListener } from "@vueuse/core";

import type { ActionChoiceProps, Choice } from "~/composables/useActionChoices";
import { needsKeys, NO_SHORTCUTS, useActionChoices } from "~/composables/useActionChoices";
import type { Icon } from "~/utils/icons";
import {
  IconAppWindow,
  IconBrowser,
  IconCaretRight,
  IconCheck,
  IconCompass,
  IconCursorClick,
  IconFolder,
  IconGear,
  IconHand,
  IconKeyboard,
  IconMagnifyingGlass,
  IconMouse,
  IconProhibit,
  IconSpeakerHigh,
  IconStack,
  IconUsers,
  IconX,
} from "~/utils/icons";

interface Row {
  key: string;
  /** A group opens and closes; a title only names the search results under it. */
  kind: "choice" | "group" | "title";
  label: string;
  group: string;
  hint?: string;
  /** The hint names the choice in effect, which is in this closed group. */
  current?: boolean;
  /** Given for a choice only. */
  choice?: Choice;
  nested?: boolean;
  /** The first group, under the choices that are always listed. */
  divided?: boolean;
}

interface Props extends ActionChoiceProps {
  /** When or why what's assigned runs. */
  kind?: string;
  /** What's wrong with what's assigned, or still missing from it. */
  notice?: string;
}

/** Shows what's assigned, with its settings in the default slot, over a list in the page to pick something else. */
const {
  modelValue,
  label,
  allowHold = true,
  defaultLabel,
  inheritLabel,
  profiles = false,
  currentName,
  extras,
  kind = "",
  notice = "",
} = defineProps<Props>();
const emit = defineEmits<{
  /** For a Shortcut, its name comes along, so the action can say it without looking it up. */
  "update:modelValue": [id: string, name?: string];
  /** A custom choice was picked and needs its keys, whose field is in the page by now. */
  record: [];
}>();

const { query, groups, current, nameOf, refreshShortcuts } = useActionChoices(() => ({
  modelValue,
  label,
  allowHold,
  defaultLabel,
  inheritLabel,
  profiles,
  currentName,
  extras,
}));
onMounted(refreshShortcuts);
useEventListener("focus", refreshShortcuts);

/** Groups whose few choices are always listed, over the ones that open. */
const PINNED = ["This button", "Other"];
const GROUP_ICONS: Record<string, Icon> = {
  "This button": IconMouse,
  Gestures: IconHand,
  "Radial menus": IconCompass,
  "Keys and shortcuts": IconKeyboard,
  "Browse and edit": IconBrowser,
  "Windows and desktops": IconAppWindow,
  "Media and brightness": IconSpeakerHigh,
  System: IconGear,
  Open: IconFolder,
  "Switch profile": IconUsers,
  Shortcuts: IconStack,
};
const CHOICE_ICONS: Record<string, Icon> = { inherit: IconUsers, none: IconProhibit };
const iconOf = (id: string | undefined, group: string | undefined) =>
  CHOICE_ICONS[id ?? ""] ?? GROUP_ICONS[group ?? ""] ?? IconCursorClick;

const searching = computed(() => !!query.value.trim());
const searchFocused = ref(false);
const openGroups = ref(new Set<string>());

const rows = computed<Row[]>(() => {
  const rowsOf = (group: { name: string; choices: Choice[] }, nested = false): Row[] =>
    group.choices.map((choice) => ({
      key: choice.id,
      kind: "choice",
      label: choice.label,
      group: group.name,
      hint: choice.hint,
      choice,
      nested,
    }));
  if (searching.value)
    return groups.value.flatMap((group): Row[] => [
      { key: `title:${group.name}`, kind: "title", label: group.name, group: group.name },
      ...rowsOf(group),
    ]);
  const pinned = groups.value.filter((group) => PINNED.includes(group.name));
  const others = groups.value.filter((group) => !PINNED.includes(group.name));
  return [
    ...pinned.flatMap((group) => rowsOf(group)),
    ...others.flatMap((group, index): Row[] => {
      const open = openGroups.value.has(group.name);
      const chosen = open ? undefined : group.choices.find((choice) => choice.id === modelValue);
      const heading: Row = {
        key: `group:${group.name}`,
        kind: "group",
        label: group.name,
        group: group.name,
        hint: chosen?.label.replace(/…$/, ""),
        current: !!chosen,
        divided: !index,
      };
      return open ? [heading, ...rowsOf(group, true)] : [heading];
    }),
  ];
});
const pressable = computed(() => rows.value.filter((row) => row.kind !== "title"));
const first = computed(() => pressable.value[0]);
const resultCount = computed(() => {
  if (!searching.value) return "";
  const count = pressable.value.length;
  return count ? `${count} ${count === 1 ? "result" : "results"}` : "No results";
});

/** One row takes Tab, the last one focused; the arrow keys reach the rest. */
const focused = ref<string | null>(null);
const tabStop = computed(() =>
  pressable.value.some((row) => row.key === focused.value) ? focused.value : first.value?.key,
);

const search = useTemplateRef("search");
const scroller = useTemplateRef("scroller");
const viewport = () => scroller.value?.viewport;
const buttons = () => [...(viewport()?.querySelectorAll<HTMLElement>("[data-row]") ?? [])];
const buttonOf = (key: string) => buttons().find((button) => button.dataset.row === key);
const topOf = (key: string) => buttonOf(key)?.getBoundingClientRect().top;

const focusRow = (index: number) => {
  const all = buttons();
  all[Math.min(index, all.length - 1)]?.focus();
};

const toggle = (group: string) => {
  if (!openGroups.value.delete(group)) openGroups.value.add(group);
};

/** Up and Down move through the rows; Right opens a group, and Left closes it from anywhere inside. */
const onRowKey = (event: KeyboardEvent, row: Row) => {
  const at = buttons().indexOf(event.currentTarget as HTMLElement);
  const open = openGroups.value.has(row.group);
  const moves: Record<string, () => void> = {
    ArrowDown: () => focusRow(at + 1),
    ArrowUp: () => (at ? focusRow(at - 1) : search.value?.focus()),
    Home: () => focusRow(0),
    End: () => focusRow(Infinity),
  };
  if (row.kind === "group") {
    moves.ArrowRight = () => (open ? focusRow(at + 1) : toggle(row.group));
    moves.ArrowLeft = () => open && toggle(row.group);
  } else if (row.nested) {
    moves.ArrowLeft = () => {
      buttonOf(`group:${row.group}`)?.focus();
      toggle(row.group);
    };
  }
  const move = moves[event.key];
  if (!move) return;
  event.preventDefault();
  move();
};

const clearSearch = () => {
  query.value = "";
  search.value?.focus();
};

/** Escape empties the search before it closes the panel. */
const onSearchEscape = (event: KeyboardEvent) => {
  if (!query.value) return;
  event.preventDefault();
  clearSearch();
};

const pick = async (id: string) => {
  emit("update:modelValue", id, nameOf(id));
  await nextTick();
  if (needsKeys(id)) emit("record");
};

const press = async (row: Row) => {
  const { choice, key } = row;
  if (choice?.id === NO_SHORTCUTS) return;
  const before = topOf(key);
  if (choice) void pick(choice.id);
  else toggle(row.group);
  await nextTick();
  // The card growing would otherwise slide this row out from under the pointer.
  const after = topOf(key);
  const scrolled = viewport();
  if (scrolled && before !== undefined && after !== undefined) scrolled.scrollTop += after - before;
};

watch(query, () => viewport()?.scrollTo({ top: 0 }), { flush: "post" });
</script>

<style scoped>
/* A press keeps its row in place itself. */
:deep(.action-list-viewport) {
  overflow-anchor: none;
}
.choice-settings:not(:has(> :not(:empty))) {
  @apply hidden;
}
</style>
