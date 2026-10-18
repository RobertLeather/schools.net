import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { phase4Routes } from './routes';

/**
 * Phase 4 — PASS Tracker class views and gaps (A11Y-04).
 */
for (const route of phase4Routes) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}
