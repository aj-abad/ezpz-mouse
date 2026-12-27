<template>
  <section class="border-t border-line">
    <div
      class="mx-auto grid max-w-7xl gap-8 px-5 py-14 sm:px-10 md:grid-cols-2 md:items-center lg:gap-16">
      <div>
        <h2 class="text-2xl font-semibold tracking-tight">Why “ezPz”?</h2>
        <p class="mt-3 max-w-prose text-lg leading-relaxed text-ink-2">
          Because we’re one-upping MX.
        </p>
        <dl class="text-xl tabular-nums sm:text-2xl">
          <div class="flex items-baseline gap-4 py-2">
            <dt class="w-[2ch] font-semibold text-lilac">MX</dt>
            <dd>= 1010 <span class="text-base text-ink-3">in Roman numerals</span></dd>
          </div>
          <div class="flex items-baseline gap-4 py-2">
            <dt class="w-[2ch] font-semibold text-lilac">Pz</dt>
            <dd>= 1011 <span class="text-base text-ink-3">in Base64</span></dd>
          </div>
        </dl>
      </div>
    </div>
  </section>
</template>

<script setup lang="ts">
const NUMERALS = [
  { name: "MX", value: 1010, system: "in Roman numerals" },
  { name: "Pz", value: 1011, system: "in Base64, obviously" },
];
</script>
