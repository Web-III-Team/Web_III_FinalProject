import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, mkdir, writeFile, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { frontendServer, publicConfig } from '../server.mjs';

const environment = {
  VITE_SUPABASE_URL: 'https://identity.example.test',
  VITE_SUPABASE_PUBLISHABLE_KEY: 'sb_publishable_fictional', VITE_OAUTH_CLIENT_ID: 'fictional-client',
  VITE_REGISTRATION_API_URL: 'https://registration.example.test',
  VITE_ATTENDANCE_API_URL: 'https://attendance.example.test', VITE_PROFILE_API_URL: 'https://profile.example.test',
  Supabase__ServiceRoleKey: 'must-not-be-public', ConnectionStrings__ProfileDb: 'must-not-be-public',
};

test('production public config is a strict whitelist and rejects insecure or missing settings', () => {
  assert.equal(Object.keys(publicConfig(environment)).length, 6);
  assert.ok(!JSON.stringify(publicConfig(environment)).includes('must-not-be-public'));
  for (const url of ['', 'http://localhost:5107', 'https://user:pass@example.test',
    'https://profile.example.test?key=value', 'https://profile.example.test/path', 'https://profile.example.test#fragment']) {
    assert.throws(() => publicConfig({ ...environment, VITE_PROFILE_API_URL: url }));
  }
  assert.throws(() => publicConfig({ ...environment, VITE_SUPABASE_PUBLISHABLE_KEY: 'sb_secret_fictional' }));
  assert.throws(() => publicConfig({ ...environment, VITE_OAUTH_CLIENT_ID: '' }));
});

test('production frontend serves runtime config, assets and OAuth callback without exposing source or secrets', async () => {
  const root = await mkdtemp(join(tmpdir(), 'webiii-client-'));
  let server;
  try {
    await mkdir(join(root, 'assets'));
    await writeFile(join(root, 'index.html'), '<html>fictional test build</html>');
    await writeFile(join(root, 'assets', 'test.js'), 'console.log("fixture");');
    await writeFile(join(root, 'server.mjs'), 'private source');
    server = frontendServer(root, environment);
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    const base = `http://127.0.0.1:${server.address().port}`;
    for (const path of ['/', '/oauth/callback?code=fake&state=fake', '/oauth/consent']) {
      const response = await fetch(base + path);
      assert.equal(response.status, 200);
      assert.equal(await response.text(), '<html>fictional test build</html>');
    }
    const config = await fetch(base + '/runtime-config.js');
    assert.equal(config.status, 200);
    assert.equal(config.headers.get('cache-control'), 'no-store');
    assert.equal(config.headers.get('x-content-type-options'), 'nosniff');
    const script = await config.text();
    assert.ok(script.includes(environment.VITE_PROFILE_API_URL));
    assert.ok(!script.includes('must-not-be-public'));
    assert.equal((await fetch(base + '/assets/test.js')).status, 200);
    assert.equal((await fetch(base + '/', { method: 'HEAD' })).status, 200);
    assert.equal((await fetch(base + '/', { method: 'POST' })).status, 405);
    for (const path of ['/server.mjs', '/.env', '/package.json', '/assets/%2e%2e%2fserver.mjs',
      '/assets/%2e%2e%5cserver.mjs', '/assets/missing.js', '/unknown']) {
      assert.equal((await fetch(base + path)).status, 404, path);
    }
    assert.equal((await fetch(base + '/%ZZ')).status, 400);
  } finally {
    if (server) await new Promise(resolve => server.close(resolve));
    // This directory was created by mkdtemp and contains only this test's fixtures.
    await rm(root, { recursive: true });
  }
});
