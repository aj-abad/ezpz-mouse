<template>
  <!-- Teleported and above dialogs, whose overlay would otherwise cover the edges and turn off the pointer. -->
  <Teleport to="body">
    <div
      v-for="[edge, place] in HANDLES"
      :key="edge"
      aria-hidden="true"
      class="pointer-events-auto fixed z-100"
      :class="place"
      @pointerdown.stop
      @mousedown.left.prevent.stop="startWindowResize(edge)" />
  </Teleport>
</template>

<script setup lang="ts">
import { startWindowResize, type WindowEdge } from "~/utils/shell";

/** The webview covers the window to its edges, so the system never sees the pointer there; these stand in for its border. */
const HANDLES: [WindowEdge, string][] = [
  ["top", "inset-x-2 top-0 h-1 cursor-ns-resize"],
  ["bottom", "inset-x-2 bottom-0 h-1 cursor-ns-resize"],
  ["left", "inset-y-2 left-0 w-1 cursor-ew-resize"],
  ["right", "inset-y-2 right-0 w-1 cursor-ew-resize"],
  ["topLeft", "top-0 left-0 size-2 cursor-nwse-resize"],
  ["topRight", "top-0 right-0 size-2 cursor-nesw-resize"],
  ["bottomLeft", "bottom-0 left-0 size-2 cursor-nesw-resize"],
  ["bottomRight", "right-0 bottom-0 size-2 cursor-nwse-resize"],
];
</script>
