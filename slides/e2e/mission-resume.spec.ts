import { expect, test } from '@playwright/test'
import http from 'node:http'
import type { AddressInfo } from 'node:net'

// Mission Control (#11) resumes a dropped SIMULATED stream with Last-Event-ID instead of closing it.
// The POST is stubbed with page.route. The stream goes to a real local SSE server on an ephemeral port,
// because Chromium adds Last-Event-ID below the layer page.route can observe. Synthetic events only.
const API = 'http://localhost:5080'
const RUN = 'run-e2e-resume'
const cors = { 'Access-Control-Allow-Origin': '*', 'Access-Control-Allow-Headers': 'Content-Type, Last-Event-ID' }

function frame(sequence: number) {
  const missionEvent = {
    sequence, kind: sequence === 5 ? 'mission.completed' : 'agent.completed', agent: `Guardian ${sequence}`,
    message: `Evento sintético ${sequence}`, gate: 'NONE', traceId: 'trace-e2e',
  }
  return `event: mission\nid: ${sequence}\ndata: ${JSON.stringify({ mode: 'SIMULATED', missionEvent })}\n\n`
}

type Reply = { status: number, body: string }

/** Answers the n-th stream request with replies[n]; awaits `hold` before the second one. */
async function sseServer(replies: Reply[], hold: Promise<void> = Promise.resolve()) {
  const lastEventIds: (string | undefined)[] = []
  const server = http.createServer(async (req, res) => {
    if (req.method === 'OPTIONS') { res.writeHead(204, cors); return res.end() }
    const index = lastEventIds.length
    lastEventIds.push(req.headers['last-event-id'] as string | undefined)
    if (index > 0) await hold
    const reply = replies[Math.min(index, replies.length - 1)]
    res.writeHead(reply.status, { ...cors, 'Content-Type': reply.status === 200 ? 'text/event-stream' : 'text/plain' })
    res.end(reply.body)
  })
  await new Promise<void>(resolve => server.listen(0, '127.0.0.1', resolve))
  const port = (server.address() as AddressInfo).port
  return { lastEventIds, url: `http://127.0.0.1:${port}`, close: () => new Promise(resolve => server.close(resolve)) }
}

async function startRun(page, streamUrl: string) {
  await page.route(`${API}/api/runs/maf-stream`, route => route.fulfill({
    status: 202, headers: cors, contentType: 'application/json',
    body: JSON.stringify({ id: RUN, scenario: 'finops-success', mode: 'SIMULATED', status: 'RUNNING' }),
  }))
  await page.route(`${API}/api/runs/${RUN}/stream`, route => route.continue({ url: `${streamUrl}/api/runs/${RUN}/stream` }))
  // The SIMULATED SSE button is developer-only: it appears with ?sse.
  await page.goto('/11?sse')
  const mission = page.getByRole('region', { name: 'Mission Control MerlinOps' })
  await mission.getByRole('button', { name: 'SIMULATED SSE' }).click()
  return mission
}

test('Mission Control resumes a dropped stream from Last-Event-ID without repeating events', async ({ page }) => {
  let release: () => void = () => {}
  const hold = new Promise<void>(resolve => { release = resolve })
  const server = await sseServer([
    // Events 1-3, then the connection ends without `complete`: a dropped stream.
    { status: 200, body: 'retry: 200\n\n' + [1, 2, 3].map(frame).join('') },
    // A server that resends 3 must not make the panel show it twice.
    { status: 200, body: [3, 4, 5].map(frame).join('') + 'event: complete\ndata: {}\n\n' },
  ], hold)
  try {
    const mission = await startRun(page, server.url)

    await expect(mission.getByText('RECONECTANDO · TRAS EL EVENTO 3')).toBeVisible()
    await expect(mission.getByRole('status').filter({ hasText: 'se reanuda tras el evento 3' })).toHaveCount(1)
    release()

    await expect(mission.getByText('mission.completed')).toBeVisible()
    const timeline = mission.getByRole('log', { name: 'Decisiones de los Guardianes' })
    await expect(timeline.locator('.sequence')).toHaveText(['05', '04', '03', '02', '01'])
    expect(server.lastEventIds).toEqual([undefined, '3'])
    await expect(mission.getByRole('alert')).toHaveCount(0)
    await expect(mission.getByText('SIMULATED · SYNTHETIC')).toBeVisible()
  } finally {
    release()
    await server.close()
  }
})

test('Mission Control gives up and keeps what it received when the run is gone after a drop', async ({ page }) => {
  const server = await sseServer([
    { status: 200, body: 'retry: 200\n\n' + [1, 2].map(frame).join('') },
    // The API restarted: the in-flight run no longer exists. A 404 is fatal for EventSource.
    { status: 404, body: '' },
  ])
  try {
    const mission = await startRun(page, server.url)
    await expect(mission.getByRole('alert')).toContainText('Stream SIMULATED cortado tras 2 eventos')
    await expect(mission.getByRole('log', { name: 'Decisiones de los Guardianes' }).locator('.sequence')).toHaveText(['02', '01'])
    expect(server.lastEventIds).toEqual([undefined, '2'])
  } finally {
    await server.close()
  }
})
