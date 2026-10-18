import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { phase6Routes } from './routes';

/**
 * Phase 6 — Communicate, Events, PASS Observe, MAT dashboard (A11Y-04).
 */
for (const route of phase6Routes) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}
