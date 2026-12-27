<template>
  <footer class="border-t border-line">
    <div
      class="mx-auto flex max-w-7xl flex-col gap-6 px-5 py-10 text-sm text-ink-3 sm:px-10 md:flex-row md:items-end md:justify-between">
      <p class="max-w-prose leading-relaxed">
        Vibe-coded with ❤️ by
        <NuxtLink to="https://ajabad.com" target="_blank" rel="noopener noreferrer"> AJ </NuxtLink>
      </p>
      <nav aria-label="Footer" class="flex shrink-0 gap-6 text-ink-2">
        <a :href="DOWNLOAD_URL" class="py-2 underline-offset-4 hover:underline">Download</a>
        <a :href="REPO_URL" class="py-2 underline-offset-4 hover:underline">GitHub</a>
      </nav>
    </div>
  </footer>
</template>

<script setup lang="ts">
import { DOWNLOAD_URL, REPO_URL } from "~/utils/links";
</script>
