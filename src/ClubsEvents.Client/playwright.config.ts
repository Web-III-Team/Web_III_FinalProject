import { defineConfig } from '@playwright/test';
import { qaOutput } from './tests/browser/output';

export default defineConfig({
  testDir: './tests/browser',
  outputDir: `${qaOutput}/results`,
  reporter: [['list'], ['html', { outputFolder: `${qaOutput}/report`, open: 'never' }]],
  use: { baseURL: 'http://127.0.0.1:5175', browserName: 'chromium', channel: 'msedge', headless: true, trace: 'retain-on-failure', screenshot: 'only-on-failure' },
  webServer: { command: 'npm run dev -- --host 127.0.0.1', url: 'http://127.0.0.1:5175', reuseExistingServer: true, timeout: 60_000 },
});
