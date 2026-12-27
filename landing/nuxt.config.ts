import tailwindcss from "@tailwindcss/vite";

export default defineNuxtConfig({
  compatibilityDate: "2026-10-01",
  ssr: true,
  modules: ["reka-ui/nuxt"],
  devtools: { enabled: false },
  css: ["~/assets/css/app.css"],
  // The desktop app's dev server owns port 3000.
  devServer: { port: 3001 },
  vite: { plugins: [tailwindcss()] },
  app: {
    head: {
      htmlAttrs: { lang: "en" },
      link: [{ rel: "icon", type: "image/svg+xml", href: "/favicon.svg" }],
      meta: [{ name: "theme-color", content: "#bc98ff" }],
    },
  },
  typescript: { strict: true },
});
