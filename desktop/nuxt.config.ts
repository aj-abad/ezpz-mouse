import tailwindcss from "@tailwindcss/vite";

// A static single-page app: the agent's window serves the generated files, and in development loads the dev server.
export default defineNuxtConfig({
  compatibilityDate: "2026-10-01",
  ssr: false,
  // Vue, Nuxt and app/components are auto-imported; composables and utils are imported where they are used.
  imports: { scan: false },
  components: [{ path: "~/components", extensions: ["vue"] }],
  devtools: { enabled: false },
  css: ["~/assets/css/app.css"],
  devServer: { host: "127.0.0.1", port: 3000 },
  vite: {
    plugins: [
      // Tailwind compiles each style block on its own, so `@apply` needs a reference to the theme. Has to come before
      // Tailwind's plugin, which skips blocks marked lang="postcss".
      {
        name: "tailwind-auto-reference",
        enforce: "pre",
        transform: {
          filter: { id: /\?vue&type=style.*&lang\.css$/, code: "@apply" },
          handler: (code) => ({ code: `@reference "~/assets/css/app.css"; ${code}`, map: null }),
        },
      },
      tailwindcss(),
    ],
    server: { strictPort: true },
    // Found late at runtime otherwise, which costs a page reload in development.
    optimizeDeps: {
      include: [
        "reka-ui",
        "motion-v",
        "three",
        "three/addons/environments/RoomEnvironment.js",
        "three/addons/loaders/GLTFLoader.js",
      ],
    },
  },
  app: {
    head: {
      htmlAttrs: { lang: "en" },
      title: "ezPz",
      meta: [
        { name: "viewport", content: "width=device-width, initial-scale=1" },
        { name: "color-scheme", content: "dark" },
      ],
    },
  },
  typescript: { strict: true },
});
