<template>
  <section :id="featuresSection" class="border-t border-line">
    <div class="mx-auto max-w-7xl px-5 py-20 sm:px-10 sm:py-28">
      <h2 class="text-4xl leading-[1.05] font-semibold tracking-tight sm:text-6xl">
        And then some
      </h2>

      <article class="mt-12 grid items-center gap-12 sm:mt-16 lg:grid-cols-2 lg:gap-16">
        <div class="max-w-prose">
          <h3 class="text-3xl leading-tight font-semibold tracking-tight sm:text-4xl">
            Radial menus
          </h3>
          <p class="text-lg text-ink-2 font-medium mb-3">
            An improvement of a feature that no one asked for, that no one asked for.
          </p>
          <p class="mt-4 text-lg leading-relaxed text-ink-2">
            L*gi cooked with the gestures feature, but let's be honest: no one asked for the awful
            actions ring that
          </p>
          <p class="mt-4 text-lg leading-relaxed text-ink-2">
            Each ring holds up to eight options, and folders can go inside folders. On an MX Master
            4, you feel a tap as each option lights up.
          </p>
        </div>
        <RadialMenuDemo />
      </article>

      <div class="mt-20 grid gap-16 border-t border-line pt-16 sm:mt-28 lg:grid-cols-2">
        <article class="flex flex-col">
          <h3 class="text-3xl leading-tight font-semibold tracking-tight">
            A dedicated gaming profile
          </h3>
          <p class="text-lg text-ink-2 font-medium mb-3">
            For the sweats who game on a 100hz mouse for some reason.
          </p>
          <p class="mt-4 max-w-prose text-lg leading-relaxed text-ink-2">
            Enable it once and it takes over any full screen app by default. Your app-specific
            profiles still take precedence, and you can list exceptions.
          </p>
          <p class="mt-4 max-w-prose text-lg leading-relaxed text-ink-2">
            The buttons a game wouldn’t recognize act as numpad keys, held for as long as you hold
            them. Bind them in the game like any other key.
          </p>
        </article>
      </div>

      <dl class="mt-20 grid gap-8 border-t border-line pt-10 sm:mt-28 md:grid-cols-2 md:gap-12">
        <div v-for="{ title, text } in EXTRAS" :key="title">
          <dt class="text-lg font-semibold">{{ title }}</dt>
          <dd class="mt-1.5 leading-relaxed text-ink-3">{{ text }}</dd>
        </div>
      </dl>
    </div>
  </section>
</template>

<script lang="ts">
export const featuresSection = "features-section";
</script>

<script setup lang="ts">
const GAME_KEYS = [
  { button: "Gesture button", key: "Num *" },
  { button: "Wheel mode button", key: "Num −" },
  { button: "Haptic panel", key: "Num +" },
];

const EXTRAS = [
  {
    title: "Change it once",
    text: "Edit a gesture or menu, and every button that uses it follows.",
  },
  {
    title: "The basics, too",
    text: "Per-app profiles, pointer speed, scrolling and Easy-Switch are all here.",
  },
];
</script>
