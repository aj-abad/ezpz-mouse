import { fileURLToPath } from "node:url";

import { includeIgnoreFile } from "@eslint/compat";
import tsParser from "@typescript-eslint/parser";
import importX from "eslint-plugin-import-x";
import simpleImportSort from "eslint-plugin-simple-import-sort";
import unusedImports from "eslint-plugin-unused-imports";
import vue from "eslint-plugin-vue";
import vueParser from "vue-eslint-parser";

// Formatting belongs to Prettier. `prettier-plugin-organize-imports` was tried for imports and
// dropped: with vue-tsc 3 it imports compiler macros (`defineProps`) and corrupts SFCs that have
// both `<script>` and `<script setup>`.
const imports = {
  plugins: {
    "import-x": importX,
    "simple-import-sort": simpleImportSort,
    "unused-imports": unusedImports,
  },
  rules: {
    "import-x/no-duplicates": "error",
    "simple-import-sort/imports": "error",
    // Uses @typescript-eslint's unused-vars logic when installed, so type-only uses count.
    "unused-imports/no-unused-imports": "error",
  },
};

export default [
  // Unlike Prettier, ESLint doesn't read .gitignore; without this it lints and --fixes other
  // sessions' worktrees and build output.
  includeIgnoreFile(fileURLToPath(new URL(".gitignore", import.meta.url))),
  { ignores: ["public/"] },
  {
    ...imports,
    files: ["**/*.{js,mjs,ts,mts}"],
    languageOptions: { parser: tsParser, sourceType: "module" },
  },
  {
    files: ["**/*.vue"],
    plugins: { ...imports.plugins, vue },
    languageOptions: {
      parser: vueParser,
      parserOptions: { parser: tsParser, sourceType: "module", extraFileExtensions: [".vue"] },
    },
    rules: {
      ...imports.rules,
      "vue/block-order": ["error", { order: ["template", "script", "style"] }],
    },
  },
];
