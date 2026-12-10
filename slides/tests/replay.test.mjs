import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
const replay=JSON.parse(readFileSync(new URL('../data/replay.json',import.meta.url),'utf8'))

test('Replay is always explicitly synthetic until authentic traces are approved',()=>{
  assert.equal(replay.provenance,'SYNTHETIC_FIXTURE')
  assert.equal(replay.scenarios.length,3)
  for(const scenario of replay.scenarios){
    assert.equal(scenario.events.length>4,true)
    assert.deepEqual(scenario.events.map(e=>e.sequence),Array.from({length:scenario.events.length},(_,i)=>i+1))
    assert.equal(new Set(scenario.events.map(e=>e.traceId)).size,1)
  }
})
test('Replay tells the three acts of the talk, in order, with INC-2042',()=>{
  assert.deepEqual(replay.scenarios.map(x=>x.id),['incident-improvement','incident-policy-block','incident-regression'])
  assert.deepEqual(replay.scenarios.map(x=>x.name),['Acto 1 · Menos vueltas','Acto 2 · Hasta aquí','Acto 3 · Vuelta a terreno seguro'])
  const text=JSON.stringify(replay.scenarios)
  assert.match(text,/INC-2042/)
  assert.match(text,/9 → 4/)
  // The talk says a PASS is not an approval and nothing is deployed: the fallback must not contradict it.
  assert.doesNotMatch(text,/approval\.simulated|deployment\.|canary|PREGRABADA|ahorro|USD/i)
})
test('Act 1 stops at a technical PASS that waits for a person',()=>{
  const events=replay.scenarios.find(x=>x.id==='incident-improvement').events
  assert.equal(replay.scenarios[0].status,'AWAITING_HUMAN_REVIEW')
  assert.equal(events.at(-1).kind,'approval.required')
  assert.equal(events.at(-1).gate,'PENDING')
})
test('Fail-closed demo cannot proceed to approval/deployment',()=>{
  const events=replay.scenarios.find(x=>x.id==='incident-policy-block').events
  assert.equal(events.find(x=>x.kind==='policy.evaluated').gate,'DENY')
  assert.match(events.find(x=>x.kind==='policy.evaluated').message,/INCIDENT_RETRY_LIMIT/)
  assert.equal(events.some(x=>x.kind.startsWith('deployment.')||x.kind.startsWith('approval.')),false)
  assert.equal(events.at(-1).kind,'mission.blocked')
})
test('Rollback follows observed regression and shows matching fingerprints',()=>{
  const events=replay.scenarios.find(x=>x.id==='incident-regression').events
  const regression=events.find(x=>x.kind==='quality.regression'), rollback=events.find(x=>x.kind==='rollback.verified')
  assert.ok(rollback.sequence>regression.sequence)
  assert.equal(regression.metric,0.73)
  assert.match(rollback.message,/SHA-256 .* coinciden/)
  assert.match(rollback.message,/en local/)
})
test('Public fixtures contain no apparent secrets, email addresses or real access tokens',()=>{
  const text=JSON.stringify(replay)
  assert.equal(/[\w.-]+@[\w.-]+\.[A-Za-z]{2,}/.test(text),false)
  assert.equal(/(BEGIN PRIVATE KEY|eyJhbGci|sk-[A-Za-z0-9]{20,})/.test(text),false)
})
