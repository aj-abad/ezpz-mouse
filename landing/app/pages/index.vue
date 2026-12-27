<template>
  <div>
    <main>
      <HeroSection />
      <TestimonialsSection />
      <FaqSection />
      <FeaturesSection />
    </main>
    <SiteFooter />
  </div>
</template>

<script setup lang="ts">
const description =
  "Remap your MX Master without an account, a cloud, or a second opinion. Endorsed by the person who made it.";

useSeoMeta({
  title: "ezPz: like Logi Options+, but better",
  description,
  ogTitle: "“It’s like Logi Options+, but better.”",
  ogDescription: description,
  ogType: "website",
});
</script>
