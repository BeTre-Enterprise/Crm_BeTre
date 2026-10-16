import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env['E2E_BASE_URL'] ?? 'http://localhost:4200';
const skipWebServer = process.env['E2E_SKIP_WEB_SERVER'] === 'true';

export default defineConfig({
  testDir: './e2e/specs',
  globalSetup: './e2e/global-setup.ts',
  fullyParallel: false,
  forbidOnly: Boolean(process.env['CI']),
  retries: process.env['CI'] ? 2 : 0,
  workers: process.env['CI'] ? 1 : undefined,
  reporter: [['list'], ['html', { open: 'never', outputFolder: '../playwright-report' }]],
  timeout: 60_000,
  expect: {
    timeout: 10_000,
  },
  use: {
    baseURL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
    actionTimeout: 15_000,
    navigationTimeout: 30_000,
  },
  projects: [
    {
      name: 'chromium',
      use: {
        ...devices['Desktop Chrome'],

        ...(process.env['E2E_CHROMIUM_PATH']
          ? { launchOptions: { executablePath: process.env['E2E_CHROMIUM_PATH'] } }
          : {}),
      },
    },
  ],
  webServer: skipWebServer
    ? undefined
    : {
      command: 'npm run start -- --host localhost --port 4200',
      cwd: '..',
      url: baseURL,
      reuseExistingServer: !process.env['CI'],
      timeout: 120_000,
    },
  outputDir: '../test-results/e2e',
});
