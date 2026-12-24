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

import { useProfileSync } from "~/composables/useProfileSync";
import { useUndoShortcuts } from "~/composables/useUndoShortcuts";
import { useWindowDrag } from "~/composables/useWindowDrag";
import { shell } from "~/utils/shell";

useWindowDrag();
useProfileSync();
useUndoShortcuts();

// The window is see-through over the system's backdrop; app.css makes the page's surfaces see-through to match.
if (shell) document.documentElement.dataset.glass = "";

// The webview's own menu (Reload, Inspect) would read as a web page's. Fields keep theirs for cut, copy and
// paste, and a dev build keeps it everywhere for the inspector.
function blockNativeMenu(event: MouseEvent) {
  const target = event.target as HTMLElement | null;
  if (!import.meta.dev && !target?.closest("input, textarea, [contenteditable]"))
    event.preventDefault();
}
onMounted(() => window.addEventListener("contextmenu", blockNativeMenu));
onBeforeUnmount(() => window.removeEventListener("contextmenu", blockNativeMenu));
</script>
