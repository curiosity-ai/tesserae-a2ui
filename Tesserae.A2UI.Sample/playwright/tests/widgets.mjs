// HtmlWidget: agent-written HTML in two sandboxed frames. A click reaches the surface; nothing reaches the network.
export async function run({ browser, base, suite, L }) {
  const tab = (page, name) => page.getByRole('tab', { name, exact: true });
  const inner = (page, id) => page.frameLocator(`iframe[data-a2ui-widget="${id}"]`).frameLocator('iframe');

  await suite.test('a click in a widget writes its value and runs its declared action, with the payload as context.widget', async () => {
    const page = await L.open(browser, base, 'Html Widgets');
    try {
      const bar = inner(page, 'bars').getByRole('button', { name: 'West: 3120' });
      await bar.waitFor({ timeout: 10000 });
      await bar.click();
      await L.surface(page).getByText('Picked: West (3120)').waitFor({ timeout: 3000 });
      await tab(page, 'To agent').click();
      const card = page.locator('.a2ui-outbound').filter({ hasText: 'region_picked' }).first();
      await card.waitFor({ timeout: 3000 });
      await card.click().catch(() => {});
      const text = (await page.locator('.a2ui-outbound').filter({ hasText: 'region_picked' }).first().innerText()).replace(/\s+/g, ' ');
      L.assert(text.includes('"widget"') && text.includes('3120'), 'action: ' + text);
      await tab(page, 'Errors').click();
      L.assert(!(await L.inspectorText(page)).includes('not implemented'), 'the action\'s formatString did not evaluate: ' + await L.inspectorText(page));
    } finally { await page.__ctx.close(); }
  });

  await suite.test('a widget reaches no network, no page, no storage, cannot navigate, and cannot act without a click', async () => {
    const ctx = await browser.newContext({ viewport: { width: 1400, height: 900 } });
    const page = await ctx.newPage();
    // Only a request the browser really sends reaches a route; one a policy refused never does.
    const leaked = [];
    await ctx.route(url => url.hostname.endsWith('leak.example'), route => { leaked.push(route.request().url()); route.fulfill({ status: 200, body: 'leaked' }); });
    try {
      // Hands off until the probe has tried everything: Playwright runs its own page scripts (waits, evaluate) as a user gesture,
      // which would hand the page the very activation the host checks for.
      await page.goto(`${base}/index.html?theme=default&dark=0#/view/${encodeURIComponent('Html Widgets')}`, { waitUntil: 'commit' });
      await L.sleep(9000);
      // What the probe found, as it wrote it to its value (the frame itself was sent to an error page by the refused navigation).
      await tab(page, 'Data model').click();
      const log = (await page.locator('.tss-jsonviewer').nth(1).innerText()).replace(/\s+/g, ' ');
      L.assert(!log.includes('REACHED'), 'the probe got out: ' + log);
      for (const what of ['fetch', 'remote image', 'WebRTC', 'the page and its cookies', 'storage']) L.assert(log.includes('"' + what + '" : "blocked"'), 'missing ' + what + ': ' + log);
      await tab(page, 'Errors').click();
      await page.getByText('navigation away from the widget').first().waitFor({ timeout: 6000 });
      await page.frameLocator('iframe[data-a2ui-widget="probe"]').getByText('tried to open another page and was stopped').waitFor({ timeout: 3000 });
      L.assert(leaked.length === 0, 'requests left the frame: ' + leaked.join(', '));
      await tab(page, 'To agent').click();
      L.assert(await page.locator('.a2ui-outbound').filter({ hasText: '"probe"' }).count() === 0, 'an action without a click reached the agent');
    } finally { await ctx.close(); }
  });

  await suite.test('the widget takes the theme: dark mode reaches it as --a2ui-* variables', async () => {
    const page = await L.open(browser, base, 'Html Widgets', { dark: true });
    try {
      const frame = inner(page, 'bars');
      await frame.getByRole('button', { name: 'West: 3120' }).waitFor({ timeout: 10000 });
      const scheme = await frame.locator('html').evaluate(e => [e.classList.contains('a2ui-dark'), getComputedStyle(e).getPropertyValue('--a2ui-fg')]);
      L.assert(scheme[0] === true && scheme[1].trim().length > 0, 'theme not applied: ' + scheme);
      await L.shot(page, 'html-widgets-default-dark');
    } finally { await page.__ctx.close(); }
  });
}
