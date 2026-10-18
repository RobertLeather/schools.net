import type { Locator, Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import type { A11yRoute } from './routes';

/**
 * WCAG 2.2 tags from axe-core (A11Y-02). Serious/critical violations fail the gate.
 */
export const axeTags = [
  'wcag2a',
  'wcag2aa',
  'wcag2aaa',
  'wcag21a',
  'wcag21aa',
  'wcag22aa',
];

export function axeShellTitle(tag: string, route: A11yRoute): string {
  return `${tag} ${route.name} ${route.path}`;
}

function formatBlocking(
  name: string,
  blocking: Awaited<ReturnType<AxeBuilder['analyze']>>['violations'],
): string {
  const blocks = blocking.map((v) => {
    const nodes = v.nodes
      .map((n) => {
        const where = n.target.join(' ');
        const why = (n.failureSummary ?? n.html).replace(/\n/g, '\n    ');
        return `  ${where}\n    ${why}`;
      })
      .join('\n');
    return `${v.id} (${v.impact}): ${v.help}\n${nodes}`;
  });
  return `Axe found ${blocking.length} blocking violation(s) on ${name}\n${blocks.join('\n')}`;
}

export async function expectNoBlockingViolations(page: Page, name: string) {
  const results = await new AxeBuilder({ page }).withTags(axeTags).analyze();
  const blocking = results.violations.filter(
    (v) => v.impact === 'serious' || v.impact === 'critical',
  );

  if (blocking.length > 0) {
    throw new Error(formatBlocking(name, blocking));
  }
}

function describeLoadFailure(path: string, err: unknown): string {
  const raw = err instanceof Error ? err.message : String(err);
  const base = process.env.A11Y_BASE_URL ?? 'http://localhost:8081';
  if (/ERR_CONNECTION_REFUSED|NS_ERROR_CONNECTION_REFUSED|ECONNREFUSED/i.test(raw)) {
    return `Could not load ${path} at ${base} (connection refused). Start the website, or set A11Y_BASE_URL.`;
  }
  if (/shared libraries|Executable doesn't exist|browserType\.launch/i.test(raw)) {
    return `Playwright Chromium failed to launch. Run: cd a11y && npx playwright install chromium\n${raw}`;
  }
  return `Could not load ${path} at ${base}. ${raw}`;
}

export async function waitForReady(page: Page) {
  try {
    await page.locator('#main-content').waitFor({ state: 'visible', timeout: 15_000 });
  } catch {
    throw new Error(
      `Page ${page.url()} did not render #main-content. The website may still be starting, or this route crashed.`,
    );
  }
  await page
    .locator('p[aria-live="polite"]')
    .waitFor({ state: 'hidden', timeout: 15_000 })
    .catch(() => {});
}

export async function gotoReady(page: Page, path: string) {
  try {
    await page.goto(path, { waitUntil: 'networkidle' });
  } catch (err) {
    throw new Error(describeLoadFailure(path, err));
  }
  await waitForReady(page);
}

export async function scanRoute(page: Page, route: A11yRoute, suffix?: string) {
  await gotoReady(page, route.path);
  const name = suffix ? `${route.name}-${suffix}` : route.name;
  await expectNoBlockingViolations(page, name);
}

export async function signInDemoAdmin(page: Page) {
  const email = process.env.A11Y_EMAIL ?? 'admin@oak.schools.local';
  const password = process.env.A11Y_PASSWORD ?? 'ChangeMe!123';

  await gotoReady(page, '/login?tenant=oak');
  await page.getByLabel(/email/i).fill(email);
  await page.getByLabel(/password/i).fill(password);
  await page.getByRole('button', { name: /^sign in$/i }).click();
  await page.waitForURL(
    (url) => {
      const path = new URL(url).pathname;
      return path === '/mis' || path.startsWith('/mis/');
    },
    { timeout: 15_000 },
  );
  await waitForReady(page);
}

export async function clickAndScan(
  page: Page,
  locator: Locator,
  name: string,
) {
  if ((await locator.count()) === 0) {
    return;
  }

  await locator.first().click();
  await waitForReady(page);
  await expectNoBlockingViolations(page, name);
}

export async function expectAaaShell(
  page: Page,
  options: { sidebar?: boolean } = {},
) {
  if ((await page.locator('a.skip-link').count()) === 0) {
    throw new Error('Missing skip link');
  }
  if (!(await page.locator('header.app-header').isVisible())) {
    throw new Error('Missing header.app-header');
  }
  if (!(await page.locator('main#main-content').isVisible())) {
    throw new Error('Missing main#main-content');
  }
  if (options.sidebar) {
    if (!(await page.locator('aside#app-sidebar').isVisible())) {
      throw new Error('Missing aside#app-sidebar');
    }
    if (!(await page.locator('nav.app-nav').isVisible())) {
      throw new Error('Missing nav.app-nav');
    }
  }
}
