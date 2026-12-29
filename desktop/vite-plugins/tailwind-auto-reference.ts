// Tailwind compiles each style block on its own, so `@apply` needs a reference to the theme. Has to come before
// Tailwind's plugin, which skips blocks marked lang="postcss".
export const tailwindAutoReference = () => ({
  name: "tailwind-auto-reference",
  enforce: "pre" as const,
  transform: {
    filter: { id: /\?vue&type=style.*&lang\.css$/, code: "@apply" },
    handler: (code: string) => ({ code: `@reference "~/assets/css/app.css"; ${code}`, map: null }),
  },
});
