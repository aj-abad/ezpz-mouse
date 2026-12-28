<template>
  <div ref="host">
    <MouseDrawing v-if="failed" class="size-full" />
  </div>
</template>

<script setup lang="ts">
import { useDevicePixelRatio, useElementSize } from "@vueuse/core";

import type { MouseModel } from "~/utils/mouseModel";
import { loadMouseModel } from "~/utils/mouseModel";

const host = useTemplateRef("host");
const { width, height } = useElementSize(host);
const { pixelRatio } = useDevicePixelRatio();

const model = shallowRef<MouseModel>();
// Without WebGL the line drawing stands in.
const failed = ref(false);

onMounted(async () => {
  try {
    const loaded = await loadMouseModel();
    loaded.canvas.className = "block size-full";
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
</script>
