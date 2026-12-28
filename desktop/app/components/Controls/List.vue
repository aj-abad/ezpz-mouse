<template>
  <UIScrollArea overlay content-class="flex flex-col gap-3">
    <ul v-for="group in groups" :key="group.id" :aria-label="group.label">
      <li v-if="group.id === 'scrolling' && device">
        <ControlsListItem
          :label="POINT_SCROLL_LABEL"
          :summary="`${profile?.pointScroll.dpi ?? device.dpi.current} DPI`"
          @click="openControl = 'pointscroll'" />
      </li>
      <li v-for="item in group.items" :key="item.control.id">
        <UIContextMenu :items="menuFor(item)">
          <ControlsListItem
            :label="item.label"
            :summary="item.summary"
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
import { POINT_SCROLL_LABEL } from "~/utils/controlMap";

defineProps<{ pulse: ControlPulse | null }>();
/** The control under the pointer, here or on the drawing. */
const hovered = defineModel<ControlId | null>("hovered", { required: true });

const { device } = useAgent();
const { profile } = useProfileView();
const { groups, openControl, menuFor } = useControls();
</script>
