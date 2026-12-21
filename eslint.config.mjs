// ESLint checks YAML only. The repository has no JavaScript apart from this file.
import { fileURLToPath } from "node:url";
import { defineConfig, includeIgnoreFile } from "eslint/config";
import yml from "eslint-plugin-yml";

export default defineConfig([
  includeIgnoreFile(fileURLToPath(new URL(".gitignore", import.meta.url))),
  { ignores: ["pnpm-lock.yaml"] },
  yml.configs.standard,
  {
    files: ["**/*.{yml,yaml}"],
    rules: {
      "yml/no-multiple-empty-lines": ["error", { max: 1 }],
      "yml/no-trailing-spaces": "error",
      // YAML reads an unquoted version such as 1.10 as the number 1.1. Quote it. fix:yaml skips this rule,
      // because the automatic fix drops the zero.
      "yml/no-trailing-zeros": "error",
    },
  },
  {
    files: [".github/workflows/*.{yml,yaml}"],
    rules: {
      // A trigger without options, such as `pull_request:`, has no value.
      "yml/no-empty-mapping-value": "off",
    },
  },
]);
