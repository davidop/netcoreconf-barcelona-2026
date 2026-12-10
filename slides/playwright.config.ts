import { defineConfig } from '@playwright/test'
import { resolvePlaywrightPort } from './playwright-port.mjs'

// PW_PORT overrides the default 3030 so two local runs (e.g. two worktrees) don't share a server.
const port = resolvePlaywrightPort()
const baseURL = `http://127.0.0.1:${port}`

export default defineConfig({
  testDir: './e2e',
  timeout: 30000,
  use: { baseURL, trace: 'on-first-retry', screenshot: 'on' },
  webServer: {
    command: `npm run build && npx vite preview --host 127.0.0.1 --port ${port} --strictPort`,
    url: baseURL,
    timeout: 120000,
    stdout: 'pipe',
    stderr: 'pipe',
    reuseExistingServer: !process.env.CI,
  },
})
