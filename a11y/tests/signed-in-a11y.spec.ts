import { expect, test } from '@playwright/test';
import {
  clickAndScan,
  expectAaaShell,
  expectNoBlockingViolations,
  gotoReady,
  signInDemoAdmin,
  waitForReady,
} from './helpers';
import { phase5Routes, phase6Routes } from './routes';

/**
 * Signed-in AAA (and AA IdP) scans for completed phases 0–7.
 * One login avoids the auth rate limit (5/min/IP+tenant).
 */
test('@aaa signed-in phases 0-7', async ({
  page,
}) => {
  test.setTimeout(360_000);
  try {
    await signInDemoAdmin(page);
  } catch {
    test.skip(true, 'Demo login did not reach /mis; start API, website, and compose-dev data services.');
    return;
  }

  await expectAaaShell(page, { sidebar: true });
  await expectNoBlockingViolations(page, 'app-home-signed-in');

  // Phase 0 — records and settings
  await gotoReady(page, '/mis/pupils');
  await expectNoBlockingViolations(page, 'pupils-signed-in');
  await clickAndScan(
    page,
    page.locator('table tbody a').first(),
    'pupil-detail-signed-in',
  );

  await gotoReady(page, '/mis/pupils/new');
  await expectNoBlockingViolations(page, 'pupil-new-signed-in');

  await gotoReady(page, '/mis/contacts');
  await expectNoBlockingViolations(page, 'contacts-signed-in');

  await gotoReady(page, '/mis/staff');
  await expectNoBlockingViolations(page, 'staff-signed-in');
  await clickAndScan(
    page,
    page.locator('table tbody a').first(),
    'staff-detail-signed-in',
  );

  await gotoReady(page, '/mis/settings');
  await expect(
    page.getByRole('radiogroup', { name: /appearance|gwedd|apariencia|изглед/i }),
  ).toBeVisible();
  await expectNoBlockingViolations(page, 'settings-signed-in');

  // Phase 1 — attendance and behaviour
  await gotoReady(page, '/mis/attendance');
  await expectNoBlockingViolations(page, 'attendance-signed-in');
  await clickAndScan(
    page,
    page.getByRole('link', { name: /^open$/i }).first(),
    'register-detail-signed-in',
  );
  await gotoReady(page, '/mis/attendance/trends');
  await expectNoBlockingViolations(page, 'attendance-trends-signed-in');

  await gotoReady(page, '/mis/behaviour');
  await expectNoBlockingViolations(page, 'behaviour-signed-in');
  await clickAndScan(
    page,
    page.locator('table tbody a').first(),
    'incident-detail-signed-in',
  );

  // Phase 2 — meals, returns, assessments, transfers
  await gotoReady(page, '/mis/meals');
  await expectNoBlockingViolations(page, 'meals-signed-in');
  await clickAndScan(
    page,
    page.locator('table tbody a').first(),
    'meal-register-detail-signed-in',
  );
  await gotoReady(page, '/mis/meals/reports');
  await expectNoBlockingViolations(page, 'meal-reports-signed-in');

  await gotoReady(page, '/mis/returns');
  await expectNoBlockingViolations(page, 'returns-signed-in');
  await clickAndScan(
    page,
    page.getByRole('link', { name: /^open$/i }).first(),
    'return-detail-signed-in',
  );

  await gotoReady(page, '/mis/assessments');
  await expectNoBlockingViolations(page, 'assessments-signed-in');

  await gotoReady(page, '/mis/transfers');
  await expectNoBlockingViolations(page, 'transfers-signed-in');

  // Phase 3 — reports
  await gotoReady(page, '/mis/reports');
  await expectNoBlockingViolations(page, 'reports-signed-in');
  await clickAndScan(
    page,
    page.getByRole('link', { name: /run report|rhedeg adroddiad|ejecutar informe|стартирай доклад/i }).first(),
    'report-detail-signed-in',
  );

  // Phase 4 — PASS Tracker
  await gotoReady(page, '/mis/tracker');
  await expectNoBlockingViolations(page, 'tracker-signed-in');
  await clickAndScan(
    page,
    page.getByRole('link', { name: /open class tracker|agor traciwr dosbarth|abrir seguimiento de clase|отвори клас тракер|all eyfs/i }).first(),
    'tracker-class-signed-in',
  );

  // Phase 5 — analytics, progress, exams
  for (const route of phase5Routes) {
    await gotoReady(page, route.path);
    await expectNoBlockingViolations(page, `${route.name}-signed-in`);
  }

  // Phase 6 — communicate, events, observe, MAT
  for (const route of phase6Routes) {
    await gotoReady(page, route.path);
    await expectNoBlockingViolations(page, `${route.name}-signed-in`);
  }

  // Phase 7 — persist Dark on the user, scan, then restore Light
  await gotoReady(page, '/mis/settings');
  await page.locator('.theme-choice__option').filter({ hasText: /dark|tywyll|oscuro|тъмна/i }).click();
  await expect(page.locator('html')).toHaveAttribute('data-bs-theme', 'dark', {
    timeout: 15_000,
  });
  await waitForReady(page);
  await expectNoBlockingViolations(page, 'settings-signed-in-dark');

  await gotoReady(page, '/mis/pupils');
  await expectNoBlockingViolations(page, 'pupils-signed-in-dark');

  await gotoReady(page, '/mis/settings');
  await page.locator('.theme-choice__option').filter({ hasText: /light|golau|claro|светла/i }).click();
  await expect(page.locator('html')).toHaveAttribute('data-bs-theme', 'light', {
    timeout: 15_000,
  });
  await waitForReady(page);
  await expectNoBlockingViolations(page, 'settings-signed-in-light');

  // AA floor — IdP config (school admin)
  await gotoReady(page, '/mis/settings/idp');
  await expectNoBlockingViolations(page, 'idp-settings-signed-in');
});
