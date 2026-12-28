<template>
  <div class="flex h-full">
    <!-- Reaches the window's edges through the page's margins, so rows scroll out of sight there. -->
    <ProfilesList class="-mb-5 -ml-5 w-60 shrink-0" />

    <!-- Starts below the nav, level with the first profile. -->
    <div class="flex min-w-0 grow pt-20">
      <div class="flex min-w-0 grow flex-col px-6">
        <ProfilesBreadcrumb />
        <ControlsMap v-model:hovered="hovered" :pulse="pulse" class="min-h-0 grow" />
        <ControlsLastAction class="shrink-0" />
      </div>

      <!-- Scrolls by itself, so the drawing stays in view beside whichever control is being set. -->
      <div class="flat-fields flex w-72 shrink-0 flex-col">
        <ControlsPanel v-if="panelOpen" :key="openControl!" class="grow" />
        <ControlsList v-else v-model:hovered="hovered" :pulse="pulse" class="grow" />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import type { ControlPulse } from "~/composables/useControls";
import { useControls } from "~/composables/useControls";
import type { ControlId, PanelId } from "~/utils/controlMap";
import { CONTROLS } from "~/utils/controlMap";

definePageMeta({
  title: "Profiles",
});

const { lastPress } = useAgent();
const { openControl, selected } = useControls();

// The open control stays remembered when a mouse without it connects, which shows the list.
const panelOpen = computed(() => !!selected.value || openControl.value === "pointscroll");

/** The control under the pointer, on the drawing or in the list. */
const hovered = ref<ControlId | null>(null);
// A clicked row is removed without a pointerleave, which would leave its popover open.
watch(openControl, () => (hovered.value = null));

// Escape closes the panel, unless it's closing a menu or popover first; those are still in the page when it arrives.
function onKey(event: KeyboardEvent) {
  if (event.defaultPrevented || event.key !== "Escape" || !openControl.value) return;
  if (!document.querySelector("[data-dismissable-layer]")) openControl.value = null;
}
onMounted(() => window.addEventListener("keydown", onKey));
onBeforeUnmount(() => window.removeEventListener("keydown", onKey));

// The mouse's own back button closes the panel, and forward opens the last one closed again.
const closed = useState<PanelId | null>("closedControl", () => null);
watch(openControl, (now, before) => {
  if (!now && before) closed.value = before;
});
const MOUSE_BACK = 3;
const MOUSE_FORWARD = 4;
function onMouseButton(event: MouseEvent) {
  if (event.button !== MOUSE_BACK && event.button !== MOUSE_FORWARD) return;
  // Otherwise the webview takes them as history and leaves the page.
  event.preventDefault();
  if (event.type !== "mouseup") return;
  if (event.button === MOUSE_BACK) openControl.value = null;
  else if (!openControl.value && closed.value) openControl.value = closed.value;
}
onMounted(() => {
  window.addEventListener("mousedown", onMouseButton);
  window.addEventListener("mouseup", onMouseButton);
});
onBeforeUnmount(() => {
  window.removeEventListener("mousedown", onMouseButton);
  window.removeEventListener("mouseup", onMouseButton);
});

// Pressing a control on the mouse lights up its dot and row, for the controls the agent can hear.
const pulse = ref<ControlPulse | null>(null);
watch(lastPress, (press) => {
  const control = CONTROLS.find((c) => c.id === press?.button);
  if (control) pulse.value = { id: control.id, n: (pulse.value?.n ?? 0) + 1 };
});
</script>
