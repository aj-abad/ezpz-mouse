<template>
  <div class="relative flex h-full flex-col">
    <div v-if="isMac" class="h-7 shrink-0" />
    <LayoutHeader />
    <div class="flex min-h-0 flex-1">
      <LayoutNav />
      <div class="flex min-w-0 flex-1 flex-col">
        <header class="flex h-20 shrink-0 items-center gap-5 px-6 py-3">
          <div class="min-w-0 flex-1">
            <h1 class="text-xl font-semibold">{{ titles[page] }}</h1>
            <p class="mt-1 text-xs text-ink-3">{{ descriptions[page] }}</p>
          </div>
          <UiScrollArea
            v-if="page === 'profiles' && ready"
            orientation="horizontal"
            class="max-w-[55%]"
            content-class="py-1"
            :viewport-attrs="{ tabindex: -1 }">
            <ProfileBar />
          </UiScrollArea>
          <span
            v-else-if="page !== 'profiles'"
            class="flex shrink-0 items-center gap-1.5 rounded-full bg-fill/60 px-2.5 py-1 text-xxs text-ink-2"
            ><IconStack class="size-3.5" /> Shared across profiles</span
          >
        </header>

        <div v-if="page === 'profiles'" class="mx-6 mb-3 h-10 shrink-0">
          <div
            v-if="ready && shared"
            role="status"
            class="flex h-full items-center gap-2 rounded-xl bg-warn-fill px-3 text-xs text-warn">
            <IconWarning class="mt-px size-4 shrink-0" />
            <p>
              {{ state?.optionsPlusRunning ? "Logi Options+" : "Another app" }} conflicts with
              {{ shared }} {{ shared === 1 ? "control" : "controls" }} on this profile.
            </p>
          </div>
        </div>

        <AnimatePresence :initial="false">
          <!-- Leave footer recovery actions reachable while the error is showing. -->
          <motion.div
            v-if="failure"
            :key="failure.id"
            class="absolute top-14 right-6 z-50 w-96 max-w-[calc(100%-3rem)]"
            :initial="{ opacity: 0 }"
            :animate="{ opacity: 1 }"
            :exit="{ opacity: 0, transition: EXIT }"
            :transition="BASE">
            <div
              role="alert"
              class="flex items-center gap-2.5 rounded-xl bg-field py-1.5 pr-1.5 pl-4 text-sm shadow-lg ring-1 ring-danger/40">
              <IconWarningCircle class="size-4 shrink-0 text-danger" />
              <p class="line-clamp-3 min-w-0 flex-1 wrap-break-word py-1" :title="failure.message">
                {{ failure.message }}
              </p>
              <button
                type="button"
                aria-label="Dismiss"
                class="grid size-7 shrink-0 place-items-center rounded-full text-ink-3 hover:bg-fill hover:text-ink"
                @click="dismissFailure">
                <IconX class="size-3.5" />
              </button>
            </div>
          </motion.div>
        </AnimatePresence>

        <main class="min-h-0 flex-1 px-6 pb-5">
          <div v-if="!pipeConnected || !device" class="grid h-full place-items-center">
            <div class="flex max-w-sm flex-col items-center text-center">
              <MouseDrawing :weight="2.5" aria-hidden="true" class="mb-3 w-36 text-ink-3" />
              <h2 class="text-lg font-semibold">
                {{ pipeConnected ? "Connect your MX Master" : "Starting ezPz" }}
              </h2>
              <p class="mt-1 text-sm text-ink-3">
                {{
                  pipeConnected
                    ? (state?.error ??
                      "Turn the mouse on and connect it to this computer over Bluetooth. It appears here on its own.")
                    : "Getting the background helper ready. It runs your buttons, even with this window closed."
                }}
              </p>
            </div>
          </div>
          <div v-show="pipeConnected && device" class="h-full"><slot /></div>
        </main>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { AnimatePresence, motion } from "motion-v";
import { computed, onBeforeUnmount, onMounted, watch } from "vue";

import { useAgent } from "~/composables/useAgent";
import type { Page } from "~/composables/usePage";
import { usePage } from "~/composables/usePage";
import { useProfileView } from "~/composables/useProfileView";
import { forgetUndo, redoLast, undoLast } from "~/composables/useUndo";
import { sharedControlCount } from "~/utils/controlMap";
import {
  IconCircleHalf,
  IconKeyboard,
  IconPath,
  IconStack,
  IconWarning,
  IconWarningCircle,
  IconX,
} from "~/utils/icons";
import { BASE, EXIT } from "~/utils/motion";
const { state, device, pipeConnected, failure, dismissFailure } = useAgent();
const ready = computed(() => pipeConnected.value && !!device.value);
const { page } = usePage();

// These outlive the pages, so they're here rather than on one.
const view = useProfileView();
// The profile shown follows the chosen one when a button or another window changes it.
watch(
  () => state.value?.selectedProfile,
  (now, before) => now && before && now !== before && view.view(now),
);
// Ctrl+Z puts back changes to the profile shown, on this mouse; changes to another one would be out of sight.
watch([() => view.profile.value?.id, () => device.value?.productId], forgetUndo);

// Ctrl+Z puts back the last change, except in a field, where it undoes typing. Macros keeps its own history.
function onKey(event: KeyboardEvent) {
  if (event.defaultPrevented || page.value === "macros") return;
  const command = isMac ? event.metaKey : event.ctrlKey;
  if (!command || event.altKey || !["KeyZ", "KeyY"].includes(event.code)) return;
  if ((event.target as HTMLElement | null)?.closest("input, textarea, [contenteditable]")) return;
  event.preventDefault();
  void (event.shiftKey || event.code === "KeyY" ? redoLast() : undoLast());
}
onMounted(() => window.addEventListener("keydown", onKey));
onBeforeUnmount(() => window.removeEventListener("keydown", onKey));
const shared = computed(() => (state.value ? sharedControlCount(state.value) : 0));
const library = computed(() => [
  {
    id: "gestures" as const,
    label: "Gestures",
    icon: IconPath,
    count: state.value?.gesturePresets.length ?? 0,
  },
  {
    id: "roses" as const,
    label: "Radial menus",
    icon: IconCircleHalf,
    count: state.value?.roseMenus.length ?? 0,
  },
  {
    id: "macros" as const,
    label: "Macros",
    icon: IconKeyboard,
    count: state.value?.macros.length ?? 0,
  },
]);
const titles: Record<Page, string> = {
  profiles: "Profiles",
  gestures: "Gestures",
  roses: "Radial menus",
  macros: "Macros",
};
const descriptions: Record<Page, string> = {
  profiles: "Choose a profile, then select a control to customize it.",
  gestures: "Turn a held button and a movement into an action.",
  roses: "Ring menus around the pointer, with folders as deep as you like.",
  macros: "Build reusable sequences of keys, text and clicks.",
};
const navClass = (id: Page) => [
  "flex h-9 w-full items-center gap-2.5 rounded-lg px-3 text-sm whitespace-nowrap font-medium transition-colors disabled:opacity-40",
  page.value === id ? "bg-accent/12 text-ink" : "text-ink-2 hover:bg-fill/60 hover:text-ink",
];
const isMac = navigator.userAgent.includes("Mac");
</script>
