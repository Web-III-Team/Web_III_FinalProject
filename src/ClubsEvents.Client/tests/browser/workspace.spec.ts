import { expect, test, type Page } from '@playwright/test';
import { qaFile } from './output';

const actorId = '11111111-1111-4111-8111-111111111111';
const club = { id: '22222222-2222-4222-8222-222222222222', name: 'Chess Club', isActive: true };
const draft = { id: '33333333-3333-4333-8333-333333333333', clubId: club.id, organizerId: actorId, title: 'Chess workshop', description: 'Learn together.', startsAt: '2026-12-01T17:00:00Z', endsAt: '2026-12-01T18:00:00Z', status: 'draft', version: 1 };

async function respond(page: Page) {
  await page.route('**/api/clubs/**', async (route) => {
    expect(route.request().headers().authorization).toBe('Bearer fixture-token');
    const url = new URL(route.request().url());
    if (url.pathname.endsWith('/eligibility')) return route.fulfill({ json: { clubId: club.id, organizerId: actorId, isActive: true, isOrganizer: true } });
    if (url.pathname.endsWith('/organizers')) return route.fulfill({ json: { clubId: club.id, organizerId: actorId } });
    return route.fulfill({ json: club });
  });
}

test('production entry remains honest when provider configuration is missing', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('button', { name: /google/i })).toBeDisabled();
  await expect(page.getByRole('button', { name: /microsoft/i })).toBeDisabled();
  await expect(page.getByRole('button', { name: 'Create club', exact: true })).toHaveCount(0);
  await expect(page.getByText(/sign-in.*available|finish.*setup|setup.*pending/i).first()).toBeVisible();
  await page.screenshot({ path: qaFile('sign-in-desktop.png'), fullPage: true });
});

test('staff can create a club, assign an organizer and inspect eligibility through browser forms', async ({ page }) => {
  await respond(page);
  await page.goto('/tests/browser.html');
  await page.getByLabel('Club name', { exact: true }).fill('Chess Club');
  const created = page.waitForRequest((request) => request.url().endsWith('/api/clubs/clubs') && request.method() === 'POST');
  await page.getByRole('button', { name: 'Create club', exact: true }).click();
  expect((await created).postDataJSON()).toEqual({ name: 'Chess Club' });
  await expect(page.getByRole('heading', { name: club.name, exact: true })).toBeVisible();
  await page.getByLabel('Organizer ID', { exact: true }).fill(actorId);
  await page.getByRole('button', { name: 'Assign organizer', exact: true }).click();
  await page.getByRole('button', { name: 'Check eligibility', exact: true }).click();
  await expect(page.getByText('Ready to plan an event')).toBeVisible();
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.screenshot({ path: qaFile('clubs-desktop.png'), fullPage: true });
});

test('event conflicts require reload and subsequent publication uses the current server revision', async ({ page }) => {
  await respond(page);
  let reloaded = false;
  await page.route('**/api/events/**', async (route) => {
    const request = route.request();
    if (request.method() === 'PUT') return route.fulfill({ status: 409, json: { status: 409, title: 'Event revision changed', code: 'event_conflict' } });
    if (request.url().endsWith('/publish')) {
      expect(request.postDataJSON()).toEqual({ version: 2 });
      return route.fulfill({ json: { ...draft, title: 'Server revision', version: 3, status: 'published' } });
    }
    const result = reloaded ? { ...draft, title: 'Server revision', version: 2 } : draft;
    reloaded = true;
    return route.fulfill({ json: result });
  });
  await page.goto('/tests/browser.html');
  await page.getByRole('button', { name: 'Events', exact: true }).click();
  await page.getByLabel('Event ID', { exact: true }).fill(draft.id);
  await page.getByRole('button', { name: 'Find event', exact: true }).click();
  await page.getByLabel(/edit event title/i).fill('My unsaved revision');
  await page.getByRole('button', { name: 'Save changes', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Reload');
  await expect(page.getByLabel(/edit event title/i)).toHaveValue('My unsaved revision');
  await expect(page.getByRole('button', { name: 'Publish event', exact: true })).toBeDisabled();
  await page.getByRole('button', { name: 'Reload event', exact: true }).click();
  await expect(page.getByLabel(/edit event title/i)).toHaveValue('Server revision');
  await page.getByRole('button', { name: 'Publish event', exact: true }).click();
  await expect(page.getByText('Event published. It is ready for registration setup.')).toBeVisible();
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.screenshot({ path: qaFile('events-desktop.png'), fullPage: true });
});

test('mobile student view fits the viewport and exposes no write controls', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/tests/browser.html?role=student');
  await expect(page.getByRole('button', { name: 'Create club', exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'Events', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Create draft', exact: true })).toHaveCount(0);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  await page.screenshot({ path: qaFile('mobile-student.png'), fullPage: true });
});

test('keyboard skip link keeps the Events section and focuses the workspace', async ({ page }) => {
  await page.goto('/tests/browser.html#events');
  await expect(page.getByRole('button', { name: 'Events', exact: true })).toHaveAttribute('aria-current', 'page');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Skip to workspace' })).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator('#main-content')).toBeFocused();
  await expect(page).toHaveURL(/#events$/);
  await expect(page.getByRole('button', { name: 'Events', exact: true })).toHaveAttribute('aria-current', 'page');
  await expect(page.getByRole('button', { name: 'Find event', exact: true })).toBeVisible();
});

test.describe('Toronto local-time validation', () => {
  test.use({ timezoneId: 'America/Toronto' });
  test('rejects the spring-forward gap without sending a creation request', async ({ page }) => {
    let creates = 0;
    await page.route('**/api/events/**', async (route) => {
      if (route.request().method() === 'POST') creates++;
      await route.fulfill({ json: draft });
    });
    await page.goto('/tests/browser.html#events');
    await page.getByLabel('Club ID', { exact: true }).fill(club.id);
    await page.getByLabel('Event title', { exact: true }).fill('Spring club gathering');
    await page.getByLabel('Starts at (local time)', { exact: true }).fill('2027-03-14T02:30');
    await page.getByLabel('Ends at (local time)', { exact: true }).fill('2027-03-14T03:30');
    await page.getByRole('button', { name: 'Create draft', exact: true }).click();
    await expect(page.getByRole('alert')).toContainText('This local time does not exist in your timezone.');
    expect(creates).toBe(0);
    await expect(page.getByRole('heading', { name: draft.title, exact: true })).toHaveCount(0);
  });
});
