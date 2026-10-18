import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { phase2Routes } from './routes';

/**
 * Phase 2 — meals, census/SWF, statutory assessments, CTF/S2S (A11Y-04).
 */
for (const route of phase2Routes) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}
