<template>
  <section class="border-t border-line">
    <div
      class="mx-auto grid max-w-7xl gap-8 px-5 py-14 sm:px-10 md:grid-cols-2 md:items-center lg:gap-16"></div>

    <div class="mx-auto max-w-7xl px-5 pb-20 sm:px-10 sm:pb-28">
      <h2 class="text-4xl leading-heading font-semibold tracking-tight sm:text-6xl">
        Questions no one asks
      </h2>
      <dl class="mt-12 divide-y divide-line border-y border-line sm:mt-16">
        <div class="faq-row grid gap-3 py-8 md:gap-16">
          <dt class="text-2xl font-semibold tracking-tight">Why “ezPz”?</dt>
          <div>
            <p class="mt-3 max-w-prose text-lg leading-relaxed text-ink-2">
              Because we’re one-upping MX.
            </p>
            <div class="text-xl tabular-nums sm:text-2xl">
              <div class="flex items-baseline gap-4 py-2">
                <div class="numeral font-semibold text-lilac">MX</div>
                <div>= 1010 <span class="text-base text-ink-3">in Roman numerals</span></div>
              </div>
              <div class="flex items-baseline gap-4 py-2">
                <dt class="numeral font-semibold text-lilac">Pz</dt>
                <dd>= 1011 <span class="text-base text-ink-3">in Base64</span></dd>
              </div>
            </div>
          </div>
        </div>

        <div
          v-for="{ question, answer } in QUESTIONS"
          :key="question"
          class="faq-row grid gap-3 py-8 md:gap-16">
          <dt class="text-xl font-semibold tracking-tight">{{ question }}</dt>
          <dd class="max-w-prose text-lg leading-relaxed text-ink-2">{{ answer }}</dd>
        </div>
      </dl>
    </div>
  </section>
</template>

<script setup lang="ts">
const QUESTIONS = [
  {
    question: "Do I need an account?",
    answer:
      "No. Profiles, gestures and menus all live on your computer. Nobody asks for your email, and there's no cloud to sign in to.",
  },
  {
    question: "Which mice does it work with?",
    answer:
      "ezPz is built for Logi MX Master mice. The haptic feedback in radial menus needs an MX Master 4.",
  },
  {
    question: "Does it replace Logi Options+?",
    answer:
      "For everyday use, yes. Per-app profiles, pointer speed, scrolling and Easy-Switch are all here, along with radial menus and swipe gestures on top.",
  },
  {
    question: "Does it work in games?",
    answer:
      "Yes. A game profile takes over whenever something goes fullscreen, and your apps' own profiles still win. Buttons a game doesn't recognize send numpad keys, held for as long as you hold the button.",
  },
  {
    question: "Can I build my own gestures and menus?",
    answer:
      "Yes. Each radial ring holds up to eight options, and folders can nest inside folders. Edit a gesture or menu once and every button that uses it follows.",
  },
  {
    question: "Does it run on Mac or Linux?",
    answer: "The download is for Windows only.",
  },
  {
    question: "Who made it?",
    answer:
      "AJ, who vibe-coded it. The code is on GitHub if you want to read it, file an issue or build it yourself.",
  },
];
</script>

<style lang="postcss" scoped>
/* Tailwind's md breakpoint. */
@media (width >= 48rem) {
  .faq-row {
    grid-template-columns: minmax(0, 1fr) minmax(0, 1.4fr);
  }
}

.numeral {
  width: 2ch;
}
</style>
