import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  workers: 1,
  timeout: 60000,
  use: {
    baseURL: 'http://127.0.0.1:4200',
    browserName: 'chromium',
    launchOptions: { executablePath: process.env['CHROMIUM_PATH'] },
    viewport: { width: 1400, height: 980 },
    screenshot: 'off',
    trace: 'off',
    video: 'off'
  }
});
