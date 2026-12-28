<template>
  <PopoverRoot v-model:open="open">
    <!-- Anchored by hand: inside the context menu, the trigger would anchor the menu instead of the popover. -->
    <PopoverAnchor as="template" :reference="trigger?.$el" />
    <UIContextMenu :items="triggerMenu">
      <PopoverTrigger
        ref="trigger"
        :aria-label="`Easy-Switch: channel ${hosts.current + 1}, ${current?.name || 'this computer'}`"
        :title="current?.name || undefined"
        class="devices-trigger group shrink-0 rounded-full flex items-center border-line border hover:bg-ink/5 aria-disabled:pointer-events-none aria-disabled:opacity-40">
        <IconLaptop :index="hosts.current" class="size-4.5 m-1.5 shrink-0 text-ink" />
        <span class="ml-auto text-sm font-normal text-ink inline-block whitespace-nowrap">
          Connected devices
        </span>
        <UIDropdownCaret class="m-1" />
      </PopoverTrigger>
    </UIContextMenu>

    <UIPopoverContent :open="open" align="start" class="flex w-104 flex-col gap-3 p-3">
      <h2 class="px-1 pt-1 text-xs font-medium text-ink-3">Connected devices</h2>
      <ul aria-label="Connected devices" class="grid grid-cols-3 gap-2">
        <li v-for="channel in hosts.channels" :key="channel.index">
          <div class="relative flex h-32 flex-col rounded-xl p-3" :class="cardClass(channel)">
            <div class="size-8">
              <IconPlus v-if="!channel.paired" class="size-full text-ink-3" />
              <component
                :is="connectionIcon(channel)"
                v-else
                class="size-full"
                :class="channel.index === hosts.current ? 'text-ink' : 'text-ink-2'" />
            </div>
            <span v-if="channel.connection" class="sr-only">
              {{ channel.connection === "bolt" ? "Logi Bolt" : "Bluetooth" }}
            </span>
            <div class="mt-auto flex flex-col">
              <InlineRename
                v-if="renaming && channel.index === hosts.current"
                class="-mx-1 flex-none mt-auto"
                :value="channel.name"
                label="This computer's name on the mouse"
                :maxlength="hosts.maxNameLength"
                @save="rename"
                @cancel="renaming = false" />
              <template v-else>
                <span
                  class="truncate text-sm"
                  :class="channel.paired ? 'font-medium' : 'text-ink-3'">
                  {{ channel.paired ? channel.name || "Unnamed computer" : "Empty" }}
                </span>
              </template>
            </div>
            <!-- The whole card is the button; the rename field sits above it when it's open. -->
            <button
              v-if="!(renaming && channel.index === hosts.current)"
              type="button"
              class="absolute inset-0 rounded-xl disabled:cursor-default"
              :disabled="!channel.paired"
              :aria-label="action(channel)"
              @click="activate(channel)" />
          </div>
        </li>
      </ul>
      <section
        v-if="others.length"
        aria-labelledby="easy-switch-shortcuts"
        class="flex flex-col gap-2 border-t border-line px-1 pt-3">
        <h3 id="easy-switch-shortcuts" class="text-xs font-medium text-ink-3">
          Keyboard shortcuts
        </h3>
        <div v-for="channel in others" :key="channel.index" class="flex items-center gap-2">
          <LayoutDeviceIcon :index="channel.index" class="size-6 shrink-0 text-xs" />
          <span class="w-24 shrink-0 truncate text-sm" :title="label(channel)">{{
            label(channel)
          }}</span>
          <div class="min-w-0 flex-1">
            <ShortcutCapture
              :model-value="shortcut(channel)"
              :label="`Shortcut to switch to ${label(channel)}`"
              @update:model-value="setShortcut(channel, $event)" />
          </div>
          <button
            v-if="shortcut(channel)"
            type="button"
            class="flex size-8 shrink-0 items-center justify-center rounded-lg text-ink-3 transition-colors duration-150 hover:bg-fill hover:text-ink"
            :aria-label="`Remove the shortcut for ${label(channel)}`"
            @click="setShortcut(channel, null)">
            <IconX class="size-4" />
          </button>
        </div>
        <p class="text-xs text-ink-3">These shortcuts work from any app on this computer.</p>
      </section>
    </UIPopoverContent>
  </PopoverRoot>
</template>

<script setup lang="ts">
import { PopoverAnchor, PopoverRoot, PopoverTrigger } from "reka-ui";

import type { HostsInfo } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import {
  IconArrowsLeftRight,
  IconBluetooth,
  IconLaptop,
  IconPencilSimple,
  IconPlus,
  IconSensors,
  IconX,
} from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";

type Channel = HostsInfo["channels"][number];

const { hosts } = defineProps<{ hosts: HostsInfo }>();
const { attempt, state } = useAgent();

const open = ref(false);
const trigger = useTemplateRef("trigger");
const renaming = ref(false);
watch(open, (isOpen) => !isOpen && (renaming.value = false));

const current = computed(() => hosts.channels.find((c) => c.index === hosts.current));
const label = (channel: Channel) => channel.name || `channel ${channel.index + 1}`;

function cardClass(channel: Channel) {
  if (channel.index === hosts.current) return "bg-panel ring-2 ring-ink";
  return channel.paired ? "bg-panel hover:bg-fill" : "ring-1 ring-line ring-dashed";
}

function connectionIcon(channel: Channel) {
  if (channel.connection === "bolt") return IconSensors;
  return channel.connection === "bluetooth" ? IconBluetooth : IconLaptop;
}

function action(channel: Channel) {
  if (channel.index === hosts.current)
    return hosts.canRename ? "Rename this computer" : "This computer";
  return `Switch the mouse to ${label(channel)}`;
}

function activate(channel: Channel) {
  if (channel.index !== hosts.current) void switchTo(channel);
  else if (hosts.canRename) startRename();
}

function startRename() {
  open.value = true;
  renaming.value = true;
}

async function switchTo(channel: Channel) {
  open.value = false;
  await attempt("switchHost", { host: channel.index }, "Couldn't switch the mouse");
}

// The mouse is out of reach from here once it's on another channel, so this computer's own channel needs no shortcut.
const others = computed(() => hosts.channels.filter((c) => c.paired && c.index !== hosts.current));

const shortcut = (channel: Channel) =>
  state.value?.hostShortcuts?.find((s) => s.host === channel.index)?.keys ?? null;

async function setShortcut(channel: Channel, keys: string[] | null) {
  await attempt("setHostShortcut", { host: channel.index, keys }, "Couldn't set that shortcut");
}

async function rename(name: string) {
  renaming.value = false;
  await attempt("setHostName", { name }, "Couldn't rename this computer");
}

const renameItem = computed<MenuEntry[]>(() =>
  hosts.canRename
    ? [{ label: "Rename this computer…", icon: IconPencilSimple, select: startRename }]
    : [],
);

function channelMenu(channel: Channel): MenuEntry[] {
  if (channel.index === hosts.current) return renameItem.value;
  if (!channel.paired) return [];
  return [
    {
      label: `Switch to ${label(channel)}`,
      icon: IconArrowsLeftRight,
      select: () => switchTo(channel),
    },
  ];
}

const triggerMenu = computed<MenuEntry[]>(() => {
  const others = hosts.channels
    .filter((c) => c.paired && c.index !== hosts.current)
    .map((c): MenuEntry => ({
      label: `Switch to ${label(c)}`,
      icon: IconArrowsLeftRight,
      select: () => switchTo(c),
    }));
  return [
    ...others,
    ...(others.length && renameItem.value.length ? ["separator" as const] : []),
    ...renameItem.value,
  ];
});
</script>

<style scoped>
.devices-trigger[data-state="open"] {
  @apply bg-fill text-ink;
}
</style>
