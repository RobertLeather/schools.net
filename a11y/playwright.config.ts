import { defineConfig } from '@playwright/test';

const baseURL = process.env.A11Y_BASE_URL ?? 'http://localhost:8081';

export default defineConfig({
  testDir: './tests',
  timeout: 60_000,
  retries: 0,
  use: {
    baseURL,
    trace: 'on-first-retry',
  },
  reporter: [['list']],
});
