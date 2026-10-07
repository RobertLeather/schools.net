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
  { path: '/app/attendance', name: 'attendance' },
  { path: '/app/attendance/trends', name: 'attendance-trends' },
  { path: '/app/attendance/registers/00000000-0000-0000-0000-000000000001', name: 'register-detail' },
  { path: '/app/behaviour', name: 'behaviour' },
  { path: '/app/behaviour/00000000-0000-0000-0000-000000000001', name: 'incident-detail' },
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

async function signInDemoAdmin(page: Page) {
  const email = process.env.A11Y_EMAIL ?? 'admin@oak.schools.local';
  const password = process.env.A11Y_PASSWORD ?? 'ChangeMe!123';

  await page.goto('/login?tenant=oak', { waitUntil: 'networkidle' });
  await page.locator('fluent-text-input[name="email"] input').fill(email);
  await page.locator('fluent-text-input[name="password"] input').fill(password);
  await page.locator('form.login-card button[type="submit"]').click();
  await page.waitForURL('**/app**', { timeout: 15_000 });
}

async function clickAppNav(page: Page, name: RegExp) {
  await page.locator('nav.app-nav').getByRole('link', { name }).first().click();
  await page.waitForTimeout(500);
}

test('@aaa signed-in AAA routes have no serious/critical axe violations', async ({ page }) => {
  try {
    await signInDemoAdmin(page);
  } catch {
    test.skip(true, 'Demo login did not reach /app; start API, website, and compose-dev data services.');
    return;
  }

  // Stay on the Blazor circuit (SessionState is in-memory). Full page.goto drops the session.
  await expectNoBlockingViolations(page, 'app-home-signed-in');

  await clickAppNav(page, /pupils|disgyblion|alumnos|ученици/i);
  await expectNoBlockingViolations(page, 'pupils-signed-in');
  const pupilLink = page.locator('table tbody a').first();
  if (await pupilLink.count()) {
    await pupilLink.click();
    await page.waitForTimeout(500);
    await expectNoBlockingViolations(page, 'pupil-detail-signed-in');
  }

  await clickAppNav(page, /contacts|cysylltiadau|contactos|контакти/i);
  await expectNoBlockingViolations(page, 'contacts-signed-in');

  await clickAppNav(page, /staff|staff|personal|персонал/i);
  await expectNoBlockingViolations(page, 'staff-signed-in');
  const staffLink = page.locator('table tbody a').first();
  if (await staffLink.count()) {
    await staffLink.click();
    await page.waitForTimeout(500);
    await expectNoBlockingViolations(page, 'staff-detail-signed-in');
  }

  await clickAppNav(page, /attendance|presenoldeb|asistencia|посещаемост/i);
  await expectNoBlockingViolations(page, 'attendance-signed-in');
  const openRegister = page.getByRole('link', { name: /^open$/i }).first();
  if (await openRegister.count()) {
    await openRegister.click();
    await page.waitForTimeout(500);
    await expectNoBlockingViolations(page, 'register-detail-signed-in');
    await clickAppNav(page, /attendance|presenoldeb|asistencia|посещаемост/i);
  }
  const trends = page.getByRole('link', { name: /view trends|tueddiadau|tendencias|тенденции/i }).first();
  if (await trends.count()) {
    await trends.click();
    await page.waitForTimeout(500);
    await expectNoBlockingViolations(page, 'attendance-trends-signed-in');
  }

  await clickAppNav(page, /behaviour|ymddygiad|conducta|поведение/i);
  await expectNoBlockingViolations(page, 'behaviour-signed-in');
  const incidentLink = page.locator('table tbody a').first();
  if (await incidentLink.count()) {
    await incidentLink.click();
    await page.waitForTimeout(500);
    await expectNoBlockingViolations(page, 'incident-detail-signed-in');
  }

  await clickAppNav(page, /settings|gosodiadau|configuración|настройки/i);
  await expectNoBlockingViolations(page, 'settings-signed-in');
});
