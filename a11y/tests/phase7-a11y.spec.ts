import { expect, test } from '@playwright/test';
import {
  expectAaaShell,
  expectNoBlockingViolations,
  gotoReady,
} from './helpers';
import { phase7ThemeRoutes } from './routes';

/**
 * Phase 7 — Bootstrap kit, Light/Dark, and MIS chrome states (UI-09, UI-12, A11Y-04).
 */

test('@aaa public home uses header-only public chrome', async ({ page }) => {
  await gotoReady(page, '/');
  await expectAaaShell(page, { sidebar: false });
  await expect(page.locator('.app-shell')).toHaveClass(/app-shell--public/);
  await expect(page.locator('.app-shell')).toHaveClass(/app-shell--no-nav/);
  await expect(page.locator('aside#app-sidebar')).toHaveCount(0);
  await expectNoBlockingViolations(page, 'home-public-chrome');
});

test('@aaa login uses header-only chrome', async ({ page }) => {
  await gotoReady(page, '/login?tenant=oak');
  await expectAaaShell(page, { sidebar: false });
  await expect(page.locator('.app-shell')).toHaveClass(/app-shell--no-nav/);
  await expect(page.locator('aside#app-sidebar')).toHaveCount(0);
  await expectNoBlockingViolations(page, 'login-header-chrome');
});

test('@aaa signed-out MIS home keeps sidebar landmarks', async ({ page }) => {
  await gotoReady(page, '/mis');
  await expectAaaShell(page, { sidebar: true });
  await expect(page.locator('.app-shell')).toHaveClass(/app-shell--mis/);
  await expectNoBlockingViolations(page, 'mis-shell-landmarks');
});

for (const theme of ['light', 'dark'] as const) {
  for (const route of phase7ThemeRoutes) {
    test(`@aaa ${route.name} ${theme} ${route.path}`, async ({
      page,
    }) => {
      await gotoReady(
        page,
        `/theme?theme=${theme}&redirectUri=${encodeURIComponent(route.path)}`,
      );
      await expect(page.locator('html')).toHaveAttribute('data-bs-theme', theme);
      await expectNoBlockingViolations(page, `${route.name}-${theme}`);
    });
  }
}

test('@aaa collapsed desktop nav', async ({
  page,
}) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.addInitScript(() => {
    localStorage.setItem('schoolsnet.navCollapsed', '1');
  });
  await gotoReady(page, '/mis');
  await expect(page.locator('#app-sidebar')).toHaveClass(/app-sidebar--collapsed/);
  await expectNoBlockingViolations(page, 'mis-collapsed-nav');
});

test('@aaa mobile MIS drawer', async ({
  page,
}) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await gotoReady(page, '/mis');
  const toggle = page.locator('button.app-menu-toggle');
  await expect(toggle).toBeVisible();
  await toggle.click();
  await expect(page.locator('#app-sidebar')).toHaveClass(/app-sidebar--open/);
  await expectNoBlockingViolations(page, 'mis-mobile-drawer');
});
