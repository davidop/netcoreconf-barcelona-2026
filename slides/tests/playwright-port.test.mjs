import test from 'node:test'
import assert from 'node:assert/strict'
import { DEFAULT_PLAYWRIGHT_PORT, resolvePlaywrightPort } from '../playwright-port.mjs'

test('Playwright uses port 3030 unless PW_PORT is set', () => {
  assert.equal(DEFAULT_PLAYWRIGHT_PORT, 3030)
  assert.equal(resolvePlaywrightPort({}), 3030)
  assert.equal(resolvePlaywrightPort({ PW_PORT: '' }), 3030)
  assert.equal(resolvePlaywrightPort({ PW_PORT: '  ' }), 3030)
})

test('PW_PORT selects another port for the web server and baseURL', () => {
  assert.equal(resolvePlaywrightPort({ PW_PORT: '3032' }), 3032)
  assert.equal(resolvePlaywrightPort({ PW_PORT: ' 4100 ' }), 4100)
})

test('An invalid PW_PORT fails instead of silently falling back to 3030', () => {
  for (const bad of ['abc', '30.5', '80', '0', '-1', '70000', '3030x']) {
    assert.throws(() => resolvePlaywrightPort({ PW_PORT: bad }), /PW_PORT must be an integer between 1024 and 65535/)
  }
})
