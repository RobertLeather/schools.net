import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { phase5Routes } from './routes';

/**
 * Phase 5 — PASS Analytics, Pupil Progress, and exams (A11Y-04).
 */
for (const route of phase5Routes) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}
