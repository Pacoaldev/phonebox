// Now playing's Tap action (#2948): tapping the track title asks the computer to run the shortcut picked in that
// widget's settings; off by default, the phone sends only which widget was tapped, and only a tap triggers it.
const { test, expect } = require('@playwright/test');
async function open(page, options) {
  await page.addInitScript((options) => {
    const config = JSON.stringify({
      night: { enabled: false }, rules: [],
      shortcuts: [{ id: 'show-tab', label: 'Show playing tab', cmd: 'show-tab' }],
      display: { language: 'en' },
      pages: [{ id: 'media-test', title: 'Media', widgets: [{ id: 'media', type: 'media', x: 0, y: 0, w: 12, h: 6, options }] }],
    });
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
  }, options);
  await page.goto('/panel/');
  await expect(page.locator('[data-id="media-test"] .w-media')).toBeVisible();
  await page.evaluate(() => {
    window.onAppPause(true); // the demo's own state would replace the media
    window.__taps = [];
    const original = window.fetch;
    window.fetch = (url, opts = {}) => {
      if (String(url).includes('/media/tap')) {
        window.__taps.push({ url: String(url), method: opts.method || 'GET', body: opts.body ?? null });
        return Promise.resolve(new Response('{"ok":true}', { headers: { 'Content-Type': 'application/json' } }));
      }
      return original(url, opts);
    };
  });
}
const apply = (page, media = null) => page.evaluate(async (media) => {
  const main = await import('/panel/main.js');
  main.applyState({ ts: 9e12 + (window.__n = (window.__n || 0) + 1), evSeq: 0,
    media: media || { app: 'Chrome', title: 'Playing in a tab', artist: 'Artist', album: '', playing: true, posMs: 30000, durMs: 200000, canSeek: true, ageMs: 0 } });
}, media);
const idle = { app: '', title: '', artist: '', album: '', playing: false, idle: true, posMs: 0, durMs: 0, canSeek: false, ageMs: 0 };
const title = (page) => page.locator('[data-id="media-test"] .m-title');
const taps = (page) => page.evaluate(() => window.__taps);

test('tapping the track title asks the computer to run the widget\'s shortcut, naming only the widget', async ({ page }) => {
  await open(page, { tapAction: 'show-tab' });
  await apply(page);
  await expect(title(page)).toHaveText('Playing in a tab');
  await expect(title(page)).toHaveAttribute('role', 'button');
  await expect(title(page)).toHaveAttribute('aria-label', 'Show playing tab');
  await title(page).click();
  await expect.poll(() => taps(page)).toHaveLength(1);
  const [tap] = await taps(page);
  expect(tap.method).toBe('POST');
  const url = new URL(tap.url, 'http://127.0.0.1:8781/');
  expect(url.pathname).toMatch(/\/api\/media\/tap$/);
  expect(url.searchParams.get('widget')).toBe('media-test/media');
  expect(tap.url).not.toContain('show-tab'); // never the shortcut id, a command or an address
  expect(tap.body).toBeNull();
});

test('a tap that slides across the title triggers nothing', async ({ page }) => {
  await open(page, { tapAction: 'show-tab' });
  await apply(page);
  const box = await title(page).boundingBox();
  const y = box.y + box.height / 2;
  await page.mouse.move(box.x + 8, y);
  await page.mouse.down();
  await page.mouse.move(box.x + box.width - 8, y, { steps: 4 });
  await page.mouse.up();
  await page.waitForTimeout(150);
  expect(await taps(page)).toEqual([]);
});

test('a right-button click on the title triggers nothing', async ({ page }) => {
  await open(page, { tapAction: 'show-tab' });
  await apply(page);
  const box = await title(page).boundingBox();
  await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2, { button: 'right' });
  await page.waitForTimeout(150);
  expect(await taps(page)).toEqual([]);
});

test('without the option, with a removed shortcut or while idle the title is not tappable', async ({ page }) => {
  await open(page, {});
  await apply(page);
  await expect(title(page)).toHaveText('Playing in a tab');
  await expect(title(page)).not.toHaveAttribute('role', 'button');
  await title(page).click();
  await page.waitForTimeout(150);
  expect(await taps(page)).toEqual([]);

  await open(page, { tapAction: 'gone' });
  await apply(page);
  await expect(title(page)).toHaveText('Playing in a tab');
  await expect(title(page)).not.toHaveAttribute('role', 'button');
  await title(page).click();
  await page.waitForTimeout(150);
  expect(await taps(page)).toEqual([]);

  await open(page, { tapAction: 'show-tab' });
  await apply(page, idle);
  await expect(title(page)).toHaveText('Nothing playing');
  await expect(title(page)).not.toHaveAttribute('role', 'button');
  await title(page).click();
  await page.waitForTimeout(150);
  expect(await taps(page)).toEqual([]);
});

test('the widget option is Off by default, lists the computer\'s shortcuts and saves the picked one', async ({ page }) => {
  await page.goto('/panel/style.css');
  await page.evaluate(() => {
    const config = {
      display: { language: 'en' }, rules: [],
      shortcuts: [{ id: 'show-tab', label: 'Show playing tab', cmd: 'show-tab' }],
      pages: [{ id: 'media-page', title: 'Media', enabled: true, widgets: [{ id: 'media', type: 'media', x: 0, y: 0, w: 6, h: 4 }] }],
    };
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify(config));
  });
  await page.goto('/settings/#pages');
  await page.waitForFunction(() => cfg && cfg.pages?.[0]?.id === 'media-page');
  await page.evaluate(() => { selWidget = 0; renderInspector(); });
  const field = page.locator('#inspector .field', { hasText: 'Tap the track title: run this shortcut' });
  const select = field.locator('select');
  await expect(select).toHaveValue('');
  await expect(select.locator('option').first()).toHaveText('Off');
  await select.selectOption('show-tab');
  await page.locator('#save').click();
  await expect(page.locator('#toast')).toHaveText(/^Saved/);
  await page.reload();
  await page.waitForFunction(() => cfg && cfg.pages?.[0]?.id === 'media-page');
  await page.evaluate(() => { selWidget = 0; renderInspector(); });
  await expect(page.locator('#inspector .field', { hasText: 'Tap the track title: run this shortcut' }).locator('select')).toHaveValue('show-tab');
});
