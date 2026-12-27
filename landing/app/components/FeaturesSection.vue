<template>
  <section :id="featuresSection" class="border-t border-line">
    <div class="mx-auto max-w-7xl px-5 py-20 sm:px-10 sm:py-28">
      <h2 class="text-4xl leading-[1.05] font-semibold tracking-tight sm:text-6xl">
        And then some
      </h2>

      <article class="mt-12 grid items-center gap-12 sm:mt-16 lg:grid-cols-2 lg:gap-16">
        <div class="max-w-prose">
          <h3 class="text-3xl leading-tight font-semibold tracking-tight sm:text-4xl">
            A radial menu in one motion
          </h3>
          <p class="mt-4 text-lg leading-relaxed text-ink-2">
            Hold a button, push towards what you want, and let go. Your pointer stays where you left
            it, and coming back to the middle cancels.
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
            Gestures that keep going
          </h3>
          <p class="mt-4 max-w-prose text-lg leading-relaxed text-ink-2">
            Swipe several times in one hold, or keep moving to keep turning the volume up. Drift
            sideways on the way and it won’t skip your song.
          </p>
          <p class="mt-4 max-w-prose text-lg leading-relaxed text-ink-2">
            Swipes are measured in millimetres on your desk, so they feel the same at any DPI.
            Double and triple clicks get actions of their own.
          </p>
          <figure class="mt-10 flex items-center gap-8 lg:mt-auto lg:pt-10">
            <svg viewBox="0 0 120 200" aria-hidden="true" class="h-50 shrink-0 fill-none">
              <path
                d="M52 190 C46 166 70 154 62 130 S38 98 56 76 S84 44 70 12"
                class="stroke-lilac"
                stroke-width="4"
                stroke-linecap="round" />
              <path
                d="M58 24 L70 10 L80 26"
                class="stroke-lilac"
                stroke-width="4"
                stroke-linecap="round"
                stroke-linejoin="round" />
              <path
                v-for="y in [160, 130, 100, 70, 40]"
                :key="y"
                :d="`M4 ${y} H116`"
                class="stroke-white/25"
                stroke-dasharray="3 5" />
            </svg>
            <figcaption class="text-ink-3">
              <span class="block text-xl font-medium text-ink">Volume up, five times</span>
              One wobbly swipe, zero skipped tracks
            </figcaption>
          </figure>
        </article>

        <article class="flex flex-col">
          <h3 class="text-3xl leading-tight font-semibold tracking-tight">
            A profile just for games
          </h3>
          <p class="mt-4 max-w-prose text-lg leading-relaxed text-ink-2">
            Turn it on once, and it takes over whenever something goes fullscreen. Your apps’ own
            profiles still win, and you can list exceptions.
          </p>
          <p class="mt-4 max-w-prose text-lg leading-relaxed text-ink-2">
            The buttons a game wouldn’t recognize act as numpad keys, held for as long as you hold
            them. Bind them in the game like any other key.
          </p>
          <dl class="mt-10 divide-y divide-line border-y border-line lg:mt-auto">
            <div
              v-for="{ button, key } in GAME_KEYS"
              :key="button"
              class="flex items-center justify-between py-3.5 text-lg">
              <dt>{{ button }}</dt>
              <dd>
                <kbd class="rounded-lg bg-panel px-3 py-1.5 font-sans text-base ring-1 ring-line">
                  {{ key }}
                </kbd>
              </dd>
            </div>
          </dl>
        </article>
      </div>

      <dl class="mt-20 grid gap-8 border-t border-line pt-10 sm:mt-28 md:grid-cols-3 md:gap-12">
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
    title: "Macros without an account",
    text: "Chain keys, clicks and text, and put them on any button. Nobody asks for your email.",
  },
  {
    title: "Change it once",
    text: "Edit a gesture, menu or macro, and every button that uses it follows.",
  },
  {
    title: "The basics, too",
    text: "Per-app profiles, pointer speed, scrolling and Easy-Switch are all here.",
  },
];
</script>
