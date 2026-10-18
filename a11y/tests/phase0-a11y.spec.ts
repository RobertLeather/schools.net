import { test } from '@playwright/test';
import {
  axeShellTitle,
  expectNoBlockingViolations,
  gotoReady,
  scanRoute,
} from './helpers';
import { phase0Mis, phase0Public } from './routes';

/**
 * Phase 0 — platform foundation: public chrome, login, records, settings (A11Y-04).
 */
for (const route of [...phase0Public, ...phase0Mis]) {
  test(axeShellTitle('@aaa', route), async ({ page }) => {
    await scanRoute(page, route, 'shell');
  });
}

test('@aaa home notice dismissed', async ({
  page,
}) => {
  await gotoReady(page, '/');
  const dismiss = page.getByRole('button', { name: /dismiss/i });
  if (await dismiss.count()) {
    await dismiss.click();
  }
  await expectNoBlockingViolations(page, 'home-notice-dismissed');
});

test('@aaa home news filter', async ({
  page,
}) => {
  await gotoReady(page, '/');
  const filter = page.locator('.school-filters button').nth(1);
  if (await filter.count()) {
    await filter.click();
  }
  await expectNoBlockingViolations(page, 'home-news-filter');
});
