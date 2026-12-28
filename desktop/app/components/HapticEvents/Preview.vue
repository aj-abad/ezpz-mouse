<template>
  <div class="flex flex-col items-center justify-center gap-6">
    <div class="flex h-26 items-center">
      <HapticEventsPattern :waveform="event.waveform" />
    </div>
    <UIButton
      variant="secondary"
      size="sm"
      :disabled="!hapticsOn"
      :aria-label="`Play ${waveformLabel(event.waveform)}`"
      @click="play(event.waveform)">
      <IconPlay filled class="size-4" /> Play
    </UIButton>
    <p v-if="!hapticsOn" class="max-w-64 text-center text-xs text-warn">
      Haptic feedback is off, so events won't play. Turn it on in
      <button type="button" class="font-medium underline" @click="goTo('profiles')">Profiles</button
      >.
    </p>
  </div>
</template>

<script setup lang="ts">
import type { HapticEvent } from "~/composables/useAgent";
import { useHapticEvents } from "~/composables/useHapticEvents";
import { usePage } from "~/composables/usePage";
import { waveformLabel } from "~/utils/haptics";
import { IconPlay } from "~/utils/icons";

defineProps<{ event: HapticEvent }>();

const { hapticsOn, play } = useHapticEvents();
const { goTo } = usePage();
</script>
