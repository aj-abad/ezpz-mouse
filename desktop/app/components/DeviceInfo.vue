<template>
  <PopoverRoot v-model:open="open">
    <!-- Anchored by hand: inside the context menu, the trigger would anchor the menu instead of the popover. -->
    <PopoverAnchor as="template" :reference="trigger?.$el" />
    <UIContextMenu :items="menu">
      <PopoverTrigger
        ref="trigger"
        class="device-trigger group flex shrink-0 items-center gap-1.5 rounded-lg p-1 hover:bg-fill bg-ink/5">
        <span class="mr-2">{{ device.name }}</span>
        <IconSensors v-if="device.connection === 'bolt'" class="size-4" />
        <IconBluetooth v-else class="size-4" />
        <LayoutBatteryStatus />
        <UIDropdownCaret />
      </PopoverTrigger>
    </UIContextMenu>
    <UIPopoverContent
      :open="open"
      align="start"
      class="flex w-80 flex-col gap-5 p-5 text-base font-normal tracking-normal">
      <dl class="device-facts grid gap-y-2.5 text-sm">
        <dt class="sr-only">Battery level</dt>
        <dd class="sr-only">{{ batteryPercent }}% <span v-if="isCharging">, charging</span></dd>
        <dt class="sr-only">Connection</dt>
        <dd class="sr-only">
          {{ device.connection === "bolt" ? "Logi Bolt" : "Bluetooth" }}
        </dd>
        <dt class="text-ink-2">Firmware</dt>
        <dd class="font-mono leading-5">{{ device.firmware }}</dd>
        <dt class="text-ink-2">Product ID</dt>
        <dd class="font-mono leading-5">{{ device.productId }}</dd>
      </dl>

      <div class="border-t border-line pt-4 text-sm" v-if="state?.optionsPlusRunning">
        <p class="text-xs font-medium text-warn">
          Logi Options+ is running and could conflict with ezPz.
        </p>
      </div>
    </UIPopoverContent>
  </PopoverRoot>
</template>

<script setup lang="ts">
import { PopoverAnchor, PopoverRoot, PopoverTrigger } from "reka-ui";

import type { DeviceState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { IconBluetooth, IconCopy, IconInfo, IconSensors } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { copyText } from "~/utils/menu";

const { device } = defineProps<{ device: DeviceState }>();
const { state } = useAgent();
const open = ref(false);
const trigger = useTemplateRef("trigger");

const isCharging = computed(() => device!.battery.charging);
const batteryPercent = computed(() => device!.battery.percent);

const menu = computed<MenuEntry[]>(() => [
  { label: "Mouse details", icon: IconInfo, select: () => (open.value = true) },
  {
    label: "Copy firmware version",
    icon: IconCopy,
    select: () => copyText(device.firmware, "firmware version"),
  },
  {
    label: "Copy product ID",
    icon: IconCopy,
    select: () => copyText(device.productId, "product ID"),
  },
]);
</script>

<style scoped>
.device-trigger[data-state="open"] {
  @apply bg-fill;
}
.device-facts {
  grid-template-columns: 6.5rem 1fr;
}
</style>
