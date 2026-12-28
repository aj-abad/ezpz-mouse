<template>
  <PopoverRoot v-model:open="open">
    <!-- Anchored by hand: inside the context menu, the trigger would anchor the menu instead of the popover. -->
    <PopoverAnchor as="template" :reference="trigger?.$el" />
    <UIContextMenu :items="menu">
      <PopoverTrigger
        ref="trigger"
        class="group flex shrink-0 items-center gap-1.5 rounded-lg p-1 hover:bg-fill bg-ink/5 data-[state=open]:bg-fill">
        {{ device.name }}
        <IconCaretDown
          class="size-4.5 shrink-0 text-ink-2 transition-transform duration-100 group-data-[state=open]:rotate-180" />
      </PopoverTrigger>
    </UIContextMenu>
    <UIPopoverContent
      :open="open"
      align="start"
      class="flex w-80 flex-col gap-5 p-5 text-base font-normal tracking-normal">
      <dl class="grid grid-cols-[6.5rem_1fr] gap-y-2.5 text-sm">
        <dt class="text-ink-3">Name</dt>
        <dd class="font-medium">{{ device.name }}</dd>
        <dt class="text-ink-3">Connection</dt>
        <dd class="font-medium">Bluetooth</dd>
        <dt class="text-ink-3">Battery</dt>
        <dd class="font-medium">
          {{ device.battery.percent }}%{{ device.battery.charging ? ", charging" : "" }}
        </dd>
        <dt class="text-ink-3">Firmware</dt>
        <dd class="font-mono text-xs leading-5">{{ device.firmware }}</dd>
        <dt class="text-ink-3">Product ID</dt>
        <dd class="font-mono text-xs leading-5">{{ device.productId }}</dd>
      </dl>

      <div class="flex flex-col gap-4 border-t border-line pt-4 text-sm">
        <SettingRow label="Start ezPz at sign-in" label-for="start-at-login">
          <UISwitch
            id="start-at-login"
            :model-value="state?.startAtLogin ?? true"
            @update:model-value="
              (enabled) =>
                attempt('setStartAtLogin', { enabled }, 'Couldn\'t change start at sign-in')
            " />
        </SettingRow>
        <CommandPathButton />
      </div>

      <div class="border-t border-line pt-4 text-sm" v-if="state?.optionsPlusRunning">
        <p class="text-xs font-medium text-warn">
          Logi Options+ is running and will conflict with ezPz.
        </p>
      </div>
    </UIPopoverContent>
  </PopoverRoot>
</template>

<script setup lang="ts">
import { PopoverAnchor, PopoverRoot, PopoverTrigger } from "reka-ui";

import type { DeviceState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { IconCaretDown, IconCopy, IconInfo, IconPower } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { copyText } from "~/utils/menu";

const { device } = defineProps<{ device: DeviceState }>();
const { state, attempt } = useAgent();
const open = ref(false);
const trigger = useTemplateRef("trigger");

const menu = computed<MenuEntry[]>(() => {
  const startAtLogin = state.value?.startAtLogin ?? true;
  return [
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
    "separator",
    {
      label: "Start at sign-in",
      icon: IconPower,
      checked: startAtLogin,
      select: () =>
        attempt("setStartAtLogin", { enabled: !startAtLogin }, "Couldn't change start at sign-in"),
    },
  ];
});
</script>
