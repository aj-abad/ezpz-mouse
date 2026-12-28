<template>
  <!-- Layout containment keeps the canvas, which is larger than this, from making the page scroll. -->
  <div ref="host" class="contain-layout">
    <MouseDrawing v-if="failed" class="size-full" />
  </div>
</template>

<script setup lang="ts">
import { useDevicePixelRatio, useElementSize } from "@vueuse/core";

import { useMouseInput } from "~/composables/useMouseInput";
import type { MouseModel } from "~/utils/mouseModel";
import { BLEED, loadMouseModel } from "~/utils/mouseModel";

const host = useTemplateRef("host");
const { width, height } = useElementSize(host);
const { pixelRatio } = useDevicePixelRatio();

const model = shallowRef<MouseModel>();
// Without WebGL the line drawing stands in.
const failed = ref(false);

onMounted(async () => {
  try {
    const loaded = await loadMouseModel();
    loaded.canvas.className = "pointer-events-none absolute";
    Object.assign(loaded.canvas.style, {
      left: `${-BLEED.left * 100}%`,
      top: `${-BLEED.top * 100}%`,
      width: `${(1 + BLEED.left + BLEED.right) * 100}%`,
      height: `${(1 + BLEED.top + BLEED.bottom) * 100}%`,
    });
    host.value?.append(loaded.canvas);
    model.value = loaded;
  } catch (error) {
    console.error("The mouse model didn't load.", error);
    failed.value = true;
  }
});

watch([model, width, height, pixelRatio], () => {
  if (width.value && height.value) model.value?.draw(width.value, height.value, pixelRatio.value);
});

const { held } = useMouseInput((wheel, angle) => model.value?.turn(wheel, angle));
watch([model, held], () => model.value?.press(held.value));
// The model outlives this component, so it mustn't come back with a button still down.
onBeforeUnmount(() => model.value?.press(new Set()));
</script>
