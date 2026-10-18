import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { phase3Routes } from './routes';

/**
 * Phase 3 — operational and SLT/MAT reports (A11Y-04).
 */
for (const route of phase3Routes) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}
