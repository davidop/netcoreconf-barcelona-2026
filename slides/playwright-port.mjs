// Port for the Playwright web server and baseURL. Default 3030; set PW_PORT to run the
// E2E suite on another port, e.g. when another local session already uses 3030.
export const DEFAULT_PLAYWRIGHT_PORT = 3030

export function resolvePlaywrightPort(env = process.env) {
  const raw = env.PW_PORT
  if (raw === undefined || raw.trim() === '') return DEFAULT_PLAYWRIGHT_PORT
  const port = Number(raw.trim())
  if (!Number.isInteger(port) || port < 1024 || port > 65535) {
    throw new Error(`PW_PORT must be an integer between 1024 and 65535, got "${raw}"`)
  }
  return port
}
