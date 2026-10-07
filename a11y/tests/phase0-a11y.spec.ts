import { test, expect, type Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

/**
 * AAA-target Phase 0 routes (see docs/a11y/page-inventory.md).
 * Serious/critical violations fail the gate (A11Y-02, A11Y-03).
 * Authenticated pages are scanned as the signed-out shell and, when demo
 * login succeeds, as the signed-in view.
 */
const publicAaaRoutes = [
  { path: '/', name: 'home' },
  { path: '/login?tenant=oak', name: 'login' },
  { path: '/login/oidc/complete', name: 'oidc-complete' },
  { path: '/not-found', name: 'not-found' },
];

const appAaaRoutes = [
  { path: '/app', name: 'app-home' },
  { path: '/app/pupils', name: 'pupils' },
  { path: '/app/pupils/00000000-0000-0000-0000-000000000001', name: 'pupil-detail' },
  { path: '/app/contacts', name: 'contacts' },
  { path: '/app/staff', name: 'staff' },
  { path: '/app/staff/00000000-0000-0000-0000-000000000001', name: 'staff-detail' },
  { path: '/app/settings', name: 'settings' },
];

const axeTags = [
  'wcag2a',
  'wcag2aa',
  'wcag2aaa',
  'wcag21a',
  'wcag21aa',
  'wcag22aa',
];

async function expectNoBlockingViolations(page: Page, name: string) {
  const results = await new AxeBuilder({ page }).withTags(axeTags).analyze();
  const blocking = results.violations.filter(
    (v) => v.impact === 'serious' || v.impact === 'critical',
  );

  expect(
    blocking,
    `${name}: ${blocking.map((v) => `${v.id}: ${v.help}`).join('\n')}`,
  ).toEqual([]);
}

for (const route of publicAaaRoutes) {
  test(`@aaa ${route.name} has no serious/critical axe violations @ ${route.path}`, async ({
    page,
  }) => {
    await page.goto(route.path, { waitUntil: 'networkidle' });
    await expectNoBlockingViolations(page, route.name);
  });
}

for (const route of appAaaRoutes) {
  test(`@aaa ${route.name} shell has no serious/critical axe violations @ ${route.path}`, async ({
    page,
  }) => {
    await page.goto(route.path, { waitUntil: 'networkidle' });
    await expectNoBlockingViolations(page, `${route.name}-shell`);
  });
}

test('@aaa signed-in AAA routes have no serious/critical axe violations', async ({ page }) => {
  const email = process.env.A11Y_EMAIL ?? 'admin@oak.schools.local';
  const password = process.env.A11Y_PASSWORD ?? 'ChangeMe!123';

  await page.goto('/login?tenant=oak', { waitUntil: 'networkidle' });
  await page.getByLabel(/email/i).fill(email);
  await page.getByLabel(/password/i).fill(password);
  await page.getByRole('button', { name: /sign in|mewngofnodi|iniciar sesión|вход/i }).click();

  try {
    await page.waitForURL('**/app**', { timeout: 15_000 });
  } catch {
    test.skip(true, 'Demo login did not reach /app; start API, website, and compose-dev data services.');
    return;
  }

  for (const route of appAaaRoutes) {
    await page.goto(route.path, { waitUntil: 'networkidle' });
    await expectNoBlockingViolations(page, `${route.name}-signed-in`);
  }
});
