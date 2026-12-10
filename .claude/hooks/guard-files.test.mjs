// Tests for the guard-files PreToolUse hook. Run: node --test .claude/hooks/
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import path from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { decide } from './guard-files.mjs';

const ROOT = path.resolve('/repo');
const WORKTREE = path.join(ROOT, '.claude', 'worktrees', 'wt');
const fakeExists = (p) => p === path.join(ROOT, 'apm.yml') || p === path.join(WORKTREE, 'apm.yml');
const at = (...parts) => path.join(ROOT, ...parts);
const run = (tool_name, tool_input) => decide({ tool_name, tool_input }, fakeExists);
const kind = (result) => result?.hookSpecificOutput.permissionDecision ?? 'allow';

test('denies reading and editing local Terraform state and variables', () => {
  for (const file of ['terraform.tfstate', 'terraform.tfstate.backup', 'terraform.tfvars', 'prod.tfvars.json']) {
    assert.equal(kind(run('Read', { file_path: at('infra', file) })), 'deny', file);
    assert.equal(kind(run('Edit', { file_path: at('infra', file) })), 'deny', file);
  }
  assert.equal(kind(run('Grep', { pattern: 'x', path: at('infra', 'terraform.tfstate') })), 'deny');
  assert.equal(kind(run('Read', { file_path: 'C:\\repo\\infra\\terraform.tfstate' })), 'deny');
});

test('allows the example variables file and Terraform sources', () => {
  assert.equal(kind(run('Read', { file_path: at('infra', 'terraform.tfvars.example') })), 'allow');
  assert.equal(kind(run('Edit', { file_path: at('infra', 'main.tf') })), 'allow');
  assert.equal(kind(run('Grep', { pattern: 'x', path: at('infra') })), 'allow');
});

test('denies hand edits of APM-generated files, in the root and in a worktree', () => {
  const generated = ['AGENTS.md', 'CLAUDE.md', '.mcp.json', 'apm.lock.yaml', '.codex/config.toml',
    '.claude/skills/presenter-ux/SKILL.md', '.agents/skills/presenter-ux/SKILL.md',
    '.github/instructions/project.instructions.md'];
  for (const rel of generated) {
    assert.equal(kind(run('Write', { file_path: at(...rel.split('/')) })), 'deny', rel);
    assert.equal(kind(run('Edit', { file_path: path.join(WORKTREE, ...rel.split('/')) })), 'deny', `worktree ${rel}`);
  }
});

test('allows reading generated files and editing their .apm sources', () => {
  assert.equal(kind(run('Read', { file_path: at('AGENTS.md') })), 'allow');
  assert.equal(kind(run('Edit', { file_path: at('.apm', 'skills', 'presenter-ux', 'SKILL.md') })), 'allow');
  assert.equal(kind(run('Edit', { file_path: at('.apm', 'instructions', 'project.instructions.md') })), 'allow');
  assert.equal(kind(run('Edit', { file_path: at('.claude', 'settings.json') })), 'allow');
  assert.equal(kind(run('Edit', { file_path: at('docs', 'AGENTS.md') })), 'allow');
});

test('allows files outside any APM repository', () => {
  assert.equal(kind(run('Write', { file_path: path.resolve('/elsewhere/AGENTS.md') })), 'allow');
});

test('ignores other tools and malformed input', () => {
  assert.equal(kind(run('Glob', { pattern: '**/*.tfstate' })), 'allow');
  assert.equal(kind(run('Bash', { command: 'cat infra/terraform.tfstate' })), 'allow'); // settings.json ask rules cover shells
  assert.equal(kind(run('Read', {})), 'allow');
  assert.equal(kind(decide(null, fakeExists)), 'allow');
});

test('the script prints a PreToolUse decision and exits 0', () => {
  const script = fileURLToPath(new URL('./guard-files.mjs', import.meta.url));
  const input = JSON.stringify({ hook_event_name: 'PreToolUse', tool_name: 'Read', tool_input: { file_path: 'infra/terraform.tfstate' } });
  const result = spawnSync(process.execPath, [script], { input, encoding: 'utf8' });
  assert.equal(result.status, 0);
  const output = JSON.parse(result.stdout);
  assert.equal(output.hookSpecificOutput.hookEventName, 'PreToolUse');
  assert.equal(output.hookSpecificOutput.permissionDecision, 'deny');

  const allowed = spawnSync(process.execPath, [script], { input: JSON.stringify({ tool_name: 'Read', tool_input: { file_path: 'README.md' } }), encoding: 'utf8' });
  assert.equal(allowed.status, 0);
  assert.equal(allowed.stdout, '');

  const broken = spawnSync(process.execPath, [script], { input: 'not json', encoding: 'utf8' });
  assert.equal(broken.status, 1);
});
