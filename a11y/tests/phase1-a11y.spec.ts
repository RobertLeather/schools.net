import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { phase1Routes } from './routes';

/**
 * Phase 1 — attendance registers/trends and behaviour incidents (A11Y-04).
 */
for (const route of phase1Routes) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}
