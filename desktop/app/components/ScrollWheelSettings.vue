<template>
  <div class="flex flex-col gap-4">
    <UISlider
      v-model="threshold"
      label="SmartShift"
      :default-value="device.smartShift.defaultAutoDisengage"
      :min="0"
      :max="MAX_THRESHOLD"
      :format="(value) => (value ? `${value}` : 'Free spin')"
      @commit="saveThreshold" />
    <!-- Means nothing while the wheel always spins freely. -->
    <UISlider
      v-if="device.smartShift.tunableTorque"
      v-model="torque"
      :class="!settings.smartShift.ratchet && 'opacity-40'"
      :disabled="!settings.smartShift.ratchet"
      label="Detent force"
      :default-value="device.smartShift.defaultTorque"
      :min="1"
      :max="100"
      :format="(value) => `${value}%`"
      @commit="(value) => saveSmartShift({ torque: value })" />
    <SettingRow
      v-if="settings.scrollInverted !== null"
      label="Reverse scroll wheel"
      :label-for="`${id}-wheel`">
      <UISwitch
        :id="`${id}-wheel`"
        :model-value="settings.scrollInverted"
        @update:model-value="
          (inverted) =>
            save('setScrollInverted', { inverted }, 'Couldn\'t change the scroll direction')
        " />
    </SettingRow>
  </div>
</template>

<script setup lang="ts">
import type { DeviceState, SmartShift } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useProfileView } from "~/composables/useProfileView";

const { device } = defineProps<{ device: DeviceState }>();
const { attempt } = useAgent();
const { profile } = useProfileView();
const id = useId();
const MAX_THRESHOLD = 50;

/** The profile's own settings, or the mouse's where it has none yet. */
const settings = computed(() => {
  const own = profile.value?.pointScroll;
  const { ratchet, autoDisengage, torque } = own?.smartShift ?? device.smartShift;
  return {
    smartShift: { ratchet, autoDisengage, torque },
    scrollInverted: own?.scrollInverted ?? device.scrollInverted,
  };
});

const save = (method: string, params: Record<string, unknown>, failure: string) =>
  attempt(method, { ...params, profile: profile.value?.id }, failure);

const threshold = ref(0);
const torque = ref(1);
// 0 stands for no ratchet. The mouse's 255, for never spinning freely, sits past the slider's end.
watchEffect(() => {
  const { ratchet, autoDisengage } = settings.value.smartShift;
  threshold.value = ratchet ? Math.min(Math.max(autoDisengage, 1), MAX_THRESHOLD) : 0;
});
watchEffect(() => (torque.value = settings.value.smartShift.torque));

function saveSmartShift(change: Partial<Pick<SmartShift, "ratchet" | "autoDisengage" | "torque">>) {
  void save(
    "setSmartShift",
    { ...settings.value.smartShift, ...change },
    "Couldn't change SmartShift",
  );
}

/** Free spin keeps the threshold, which the mouse's own mode switch goes back to. */
function saveThreshold(value: number) {
  saveSmartShift(value ? { ratchet: true, autoDisengage: value } : { ratchet: false });
}
</script>
