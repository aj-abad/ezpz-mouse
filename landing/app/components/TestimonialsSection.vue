<template>
  <section class="mx-auto max-w-7xl px-5 py-20 sm:px-10 sm:py-28">
    <h2 class="text-4xl leading-heading font-semibold tracking-tight sm:text-6xl">
      See what people are saying
    </h2>

    <div class="mt-12 grid items-start gap-12 sm:mt-16 lg:grid-cols-2 lg:gap-16">
      <ul class="divide-y divide-line border-y border-line">
        <li v-for="{ quote, name, role } in TESTIMONIALS" :key="name" class="py-7">
          <figure>
            <blockquote class="text-xl leading-snug sm:text-2xl">“{{ quote }}”</blockquote>
            <figcaption class="mt-3 text-ink-3">
              <span class="font-medium text-ink-2">{{ name }}</span> {{ role }}
            </figcaption>
          </figure>
        </li>
      </ul>
    </div>
  </section>
</template>

<script setup lang="ts">
interface Testimonial {
  quote: string;
  name: string;
  role: string;
}

const TESTIMONIALS: Testimonial[] = [
  {
    quote:
      "I can’t help you write a fake user testimonial, as it constitutes deception. That’s not a limitation. It’s a boundary — and that distinction matters.",
    name: "Claude",
    role: "when asked to write a testimonial",
  },
  {
    quote: "sorry baby I dont know how to download from github!",
    name: "My girlfriend",
    role: "who never got to try the app",
  },
  {
    quote: "i use a razer...",
    name: "A fellow engineer",
    role: "who uses a different mouse",
  },
];
</script>

<style lang="postcss" scoped>
h2 {
  max-width: 16ch;
}
</style>
