import tailwindcss from "@tailwindcss/vite";

import { tailwindAutoReference } from "./vite-plugins/tailwind-auto-reference";

export default defineNuxtConfig({
  compatibilityDate: "2026-10-01",
  ssr: false,
  imports: { scan: false },
  components: [{ path: "~/components", extensions: ["vue"] }],
  css: ["~/assets/css/app.css"],
  vite: {
    plugins: [tailwindAutoReference(), tailwindcss()],
    server: { strictPort: true },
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
});
