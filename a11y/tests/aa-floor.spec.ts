import { test } from '@playwright/test';
import { axeShellTitle, scanRoute } from './helpers';
import { aaFloorRoutes } from './routes';

const idp = aaFloorRoutes.find((r) => r.path === '/mis/settings/idp')!;
const errorPage = aaFloorRoutes.find((r) => r.path === '/Error')!;

/**
 * AA-floor pages (A11Y-01 remainder): IdP config and generic error.
 * One test() per route so Playwright locations stay unique.
 */
test(axeShellTitle('@aa', idp), async ({ page }) => {
  await scanRoute(page, idp, 'shell');
});

test(axeShellTitle('@aa', errorPage), async ({ page }) => {
  await scanRoute(page, errorPage, 'shell');
});
