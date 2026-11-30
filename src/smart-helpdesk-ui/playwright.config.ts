import { defineConfig } from "@playwright/test";
export default defineConfig({
  testDir: "e2e",
  timeout: 60000,
  workers: 1,
  use: {
    baseURL: "http://127.0.0.1:4200",
    headless: true,
    channel: "chrome",
    screenshot: "only-on-failure",
  },
  reporter: [
    ["list"],
    ["json", { outputFile: "../../artifacts/verification/browser-tests.json" }],
  ],
  outputDir: "../../artifacts/browser-tests",
});
