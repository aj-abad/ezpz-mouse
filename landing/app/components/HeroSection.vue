<template>
  <section class="relative isolate flex min-h-svh flex-col overflow-hidden bg-lilac text-on-ink">
    <header class="flex items-center justify-between px-5 py-5 sm:px-10">
      <span class="text-2xl font-semibold tracking-tight">ezPz</span>
      <a :href="REPO_URL" class="py-2 font-medium underline-offset-4 hover:underline">GitHub</a>
    </header>

    <div class="px-5 pt-6 sm:px-10 sm:pt-10">
      <figure>
        <blockquote>
          <h1 class="quote-type flex leading-none">
            <span class="select-none pointer-events-none text-black/60" aria-hidden="true">“</span>
            <div>
              <span>It’s like </span> <br />
              <span aria-label="that one other mouse app">L*gi Opt**ns+,</span> <br />
              but better.<span
                class="select-none pointer-events-none text-black/60"
                aria-hidden="true"
                >”</span
              >
            </div>
          </h1>
        </blockquote>
        <figcaption class="mt-7 flex text-lg sm:text-xl">
          <span aria-hidden="true" class="quote-type invisible h-0 leading-none select-none"
            >“</span
          >
          <span class="attribution text-2xl font-medium">
            -
            <NuxtLink
              to="https://github.com/aj-abad"
              rel="noopener noreferrer"
              target="_blank"
              class="font-semibold underline">
              Me</NuxtLink
            >, who developed it</span
          >
        </figcaption>
      </figure>

      <div class="pitch mt-12 text-pretty pb-8 flex">
        <span aria-hidden="true" class="quote-type invisible h-0 leading-none select-none">“</span>
        <div>
          <p class="text-xl leading-snug font-medium">
            Do everything you can with the purple mouse app
            <a :href="`#${featuresSection}`" class="underline">and then some</a>, without the
            account and telemetry BS.
          </p>
          <a
            :href="DOWNLOAD_URL"
            class="mt-6 inline-flex h-13 items-center rounded-xl bg-on-ink px-6 text-lg font-medium text-white ease-out hover:bg-black">
            Download for Windows
          </a>
        </div>
      </div>
    </div>
  </section>
</template>

<script setup lang="ts">
import { DOWNLOAD_URL, REPO_URL } from "~/utils/links";

import { featuresSection } from "./FeaturesSection.vue";
</script>

<style lang="postcss" scoped>
section {
  --quote-size: clamp(3.25rem, min(10vw, 17svh), 9rem);
}

.quote-type {
  font-size: var(--quote-size);
  font-weight: 600;
  letter-spacing: -0.045em;
}

/* Matches the blank space left of the quote's large letters. */
.attribution {
  margin-left: calc(var(--quote-size) * 0.055);
}

.pitch {
  max-width: 55ch;
}
</style>
