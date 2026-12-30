<template>
  <!-- With Reduce Motion on, movement turns into fades; nothing that carries meaning is lost. -->
  <MotionConfig reduced-motion="user">
    <TooltipProvider :delay-duration="300">
      <NuxtLayout>
        <NuxtPage />
      </NuxtLayout>
    </TooltipProvider>
  </MotionConfig>
</template>

<script setup lang="ts">
import { MotionConfig } from "motion-v";
import { TooltipProvider } from "reka-ui";

import { useBrowserControls } from "~/composables/useBrowserControls";
import { useProfileSync } from "~/composables/useProfileSync";
import { useUndoShortcuts } from "~/composables/useUndoShortcuts";
import { useWindowDrag } from "~/composables/useWindowDrag";
import { shell } from "~/utils/shell";

useWindowDrag();
useBrowserControls();
useProfileSync();
useUndoShortcuts();

// The window is see-through over the system's backdrop; app.css makes the page's surfaces see-through to match.
if (shell) {
  document.documentElement.dataset.glass = navigator.userAgent.includes("Mac") ? "mac" : "windows";
}
</script>
