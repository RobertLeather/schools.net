import { test, expect } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

/**
 * AAA-target Phase 0 routes (see docs/a11y/page-inventory.md).
 * Serious/critical violations fail the gate (A11Y-02, A11Y-03).
 */
const aaaRoutes = [
  { path: '/', name: 'home' },
  { path: '/login?tenant=oak', name: 'login' },
  { path: '/not-found', name: 'not-found' },
];

const axeTags = [
  'wcag2a',
  'wcag2aa',
  'wcag2aaa',
  'wcag21a',
  'wcag21aa',
  'wcag22aa',
];

for (const route of aaaRoutes) {
  test(`@aaa ${route.name} has no serious/critical axe violations @ ${route.path}`, async ({ page }) => {
    await page.goto(route.path, { waitUntil: 'networkidle' });

    const results = await new AxeBuilder({ page })
      .withTags(axeTags)
      .analyze();

    const blocking = results.violations.filter(
      (v) => v.impact === 'serious' || v.impact === 'critical',
    );

    expect(
      blocking,
      blocking.map((v) => `${v.id}: ${v.help}`).join('\n'),
    ).toEqual([]);
  });
}
