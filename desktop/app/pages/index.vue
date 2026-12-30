<template>
  <div class="flex h-full">
    <ProfilesList class="relative z-1 -mb-5 -ml-5 w-60 shrink-0" />

    <!-- The light on the mouse falls behind the lists and the title, so they are positioned above it. -->
    <!-- Starts below the nav, so the title is level with the first profile. A grid, so the list of controls can
         share the mouse's row and sit level with its middle. -->
    <div
      class="grid min-w-0 grow grid-cols-[minmax(0,1fr)_auto] grid-rows-[auto_minmax(0,1fr)_auto] gap-x-6 pt-20 pl-6">
      <!-- Centres the title on a row of the list of profiles. -->
      <div class="relative z-1 col-start-1 pt-1">
        <ProfilesBreadcrumb />
      </div>
      <ControlsMap v-model:hovered="hovered" :pulse="pulse" class="col-start-1 min-h-0" />
      <ControlsLastAction class="col-start-1" />
      <!-- Settings take the full height and more width than the list, which the mouse shrinks to give. -->
      <div
        class="flat-fields relative col-start-2 flex min-h-0 flex-col"
        :class="
          panelOpen ? 'row-span-3 row-start-1 w-96 lg:w-96' : 'row-start-2 w-80 justify-center'
        ">
        <ControlsPanel v-if="panelOpen" :key="openControl!" class="grow" />
        <ControlsList v-else v-model:hovered="hovered" :pulse="pulse" />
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
const { openControl, panelOpen } = useControls();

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
