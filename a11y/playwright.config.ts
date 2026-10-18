import { defineConfig } from '@playwright/test';
import { applyLinuxLibraries } from './linux-libs';

applyLinuxLibraries();

const baseURL = process.env.A11Y_BASE_URL ?? 'http://localhost:8081';

function spawnEnv(): Record<string, string> {
  const env: Record<string, string> = {};
  for (const [key, value] of Object.entries(process.env)) {
    if (value !== undefined) {
      env[key] = value;
    }
  }
  return env;
}

export default defineConfig({
  testDir: './tests',
  timeout: 60_000,
  retries: 0,
  // One worker: Blazor Server circuits plus login rate limits (5/min/IP+tenant).
  workers: 1,
  fullyParallel: false,
  use: {
    baseURL,
    trace: 'on-first-retry',
    ...(process.platform === 'linux'
      ? { launchOptions: { env: spawnEnv() } }
      : {}),
  },
  reporter: [['list']],
});
