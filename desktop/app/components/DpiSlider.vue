<template>
  <UISlider
    v-model="dpi"
    label="DPI"
    plain-label
    :default-value="device.dpi.default"
    :min="device.dpi.min"
    :max="device.dpi.max"
    :step="device.dpi.step"
    @commit="save" />
</template>

<script setup lang="ts">
import type { DeviceState } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { useProfileView } from "~/composables/useProfileView";

const { device } = defineProps<{ device: DeviceState }>();
const { attempt } = useAgent();
const { profile } = useProfileView();

const dpi = ref(0);
// The profile's own DPI, or the mouse's where it has none yet.
watchEffect(() => (dpi.value = profile.value?.pointScroll.dpi ?? device.dpi.current));

const save = (value: number) =>
  attempt("setDpi", { dpi: value, profile: profile.value?.id }, "Couldn't change the DPI");
</script>
