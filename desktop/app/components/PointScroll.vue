<template>
  <div class="flex flex-col gap-4">
    <UiSlider
      v-model="dpi"
      label="DPI"
      :default-value="device.dpi.default"
      :min="device.dpi.min"
      :max="device.dpi.max"
      :step="device.dpi.step"
      @commit="(value) => save('setDpi', { dpi: value }, 'Couldn\'t change the DPI')" />
    <SettingRow label="SmartShift" :label-for="`${id}-smartshift`">
      <UiSwitch
        :id="`${id}-smartshift`"
        :model-value="settings.smartShift.ratchet"
        @update:model-value="(ratchet) => saveSmartShift({ ratchet })" />
    </SettingRow>
    <!-- Neither means anything while the wheel always spins freely. -->
    <UiSlider
      v-model="threshold"
      :class="!settings.smartShift.ratchet && 'opacity-40'"
      :disabled="!settings.smartShift.ratchet"
      label="Threshold"
      :default-value="device.smartShift.defaultAutoDisengage"
      :min="1"
      :max="MAX_THRESHOLD"
      @commit="(value) => saveSmartShift({ autoDisengage: value })" />
    <UiSlider
      v-if="device.smartShift.tunableTorque"
      v-model="torque"
      :class="!settings.smartShift.ratchet && 'opacity-40'"
      :disabled="!settings.smartShift.ratchet"
      label="Scroll detent"
      :default-value="device.smartShift.defaultTorque"
      :min="1"
      :max="100"
      :format="(value) => `${value}%`"
      @commit="(value) => saveSmartShift({ torque: value })" />
    <SettingRow
      v-if="settings.scrollInverted !== null"
      label="Reverse scroll wheel"
      :label-for="`${id}-wheel`">
      <UiSwitch
        :id="`${id}-wheel`"
        :model-value="settings.scrollInverted"
        @update:model-value="
          (inverted) =>
            save('setScrollInverted', { inverted }, 'Couldn\'t change the scroll direction')
        " />
    </SettingRow>
    <SettingRow
      v-if="device.thumbWheel && profile"
      label="Reverse thumb wheel"
      :label-for="`${id}-thumb`">
      <UiSwitch
        :id="`${id}-thumb`"
        :model-value="profile.thumbWheel.inverted"
        @update:model-value="reverseThumbWheel" />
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
    dpi: own?.dpi ?? device.dpi.current,
    smartShift: { ratchet, autoDisengage, torque },
    scrollInverted: own?.scrollInverted ?? device.scrollInverted,
  };
});

const save = (method: string, params: Record<string, unknown>, failure: string) =>
  attempt(method, { ...params, profile: profile.value?.id }, failure);

const dpi = ref(0);
const threshold = ref(1);
const torque = ref(1);
watchEffect(() => (dpi.value = settings.value.dpi));
// The mouse's 255, for never spinning freely, sits past the slider's end.
watchEffect(
  () =>
    (threshold.value = Math.min(
      Math.max(settings.value.smartShift.autoDisengage, 1),
      MAX_THRESHOLD,
    )),
);
watchEffect(() => (torque.value = settings.value.smartShift.torque));

function saveSmartShift(change: Partial<Pick<SmartShift, "ratchet" | "autoDisengage" | "torque">>) {
  void save(
    "setSmartShift",
    { ...settings.value.smartShift, ...change },
    "Couldn't change SmartShift",
  );
}

function reverseThumbWheel(inverted: boolean) {
  const { id, thumbWheel } = profile.value!;
  void attempt(
    "setThumbWheel",
    { thumbWheel: { ...thumbWheel, inverted }, profile: id },
    "Couldn't change the thumb wheel",
  );
}
</script>
