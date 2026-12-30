<template>
  <UIScrollArea overlay content-class="flex flex-col gap-3 bg-fill p-1 rounded-xl">
    <DpiSlider v-if="device" :device class="px-3 pt-2" />
    <ul v-for="group in groups" :key="group.id" :aria-label="group.label">
      <li v-if="group.id === 'scrolling' && device">
        <ControlsListItem
          :label="SCROLL_WHEEL_LABEL"
          :summary="scrollSummary"
          @click="openControl = 'scrollwheel'" />
      </li>
      <li v-for="item in group.items" :key="item.control.id">
        <UIContextMenu :items="menuFor(item)">
          <ControlsListItem
            :label="item.label"
            :summary="item.summary"
            :mode="item.mode"
            :customized="item.customized"
            :shared="item.shared"
            :highlighted="hovered === item.control.id"
            :pulse="pulse?.id === item.control.id ? pulse.n : undefined"
            @click="openControl = item.control.id"
            @pointerenter="hovered = item.control.id"
            @pointerleave="hovered = null" />
        </UIContextMenu>
      </li>
    </ul>
  </UIScrollArea>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";
import type { ControlPulse } from "~/composables/useControls";
import { useControls } from "~/composables/useControls";
import { useProfileView } from "~/composables/useProfileView";
import type { ControlId } from "~/utils/controlMap";
import { SCROLL_WHEEL_LABEL } from "~/utils/controlMap";

defineProps<{ pulse: ControlPulse | null }>();
/** The control under the pointer, here or on the drawing. */
const hovered = defineModel<ControlId | null>("hovered", { required: true });

const { device } = useAgent();
const { profile } = useProfileView();
const { groups, openControl, menuFor } = useControls();

const scrollSummary = computed(() => {
  const own = profile.value?.pointScroll;
  const ratchet = own?.smartShift?.ratchet ?? device.value?.smartShift.ratchet;
  const inverted = own?.scrollInverted ?? device.value?.scrollInverted;
  return `${ratchet ? "SmartShift" : "Free spin"}${inverted ? ", reversed" : ""}`;
});
</script>
