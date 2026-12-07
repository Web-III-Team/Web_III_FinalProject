import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, mkdir, writeFile, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { frontendServer, publicConfig } from '../server.mjs';

const environment = {
  "VITE_SUPABASE_URL": "https://identity.example.test",
  "VITE_SUPABASE_ANON_KEY": "sb_publishable_fictional",
  "VITE_VENUES_API_URL": "https://venues.example.test",
  "Supabase__ServiceRoleKey": "must-not-be-public",
  "ConnectionStrings__VenuesDb": "must-not-be-public"
};

test('production public config is a strict whitelist and rejects insecure or missing settings', () => {
  assert.equal(Object.keys(publicConfig(environment)).length, 3);
  assert.ok(!JSON.stringify(publicConfig(environment)).includes('must-not-be-public'));
  for (const url of ['', 'http://localhost:5000', 'https://user:pass@example.test',
    'https://api.example.test?key=value', 'https://api.example.test/path', 'https://api.example.test#fragment']) {
    assert.throws(() => publicConfig({ ...environment, VITE_VENUES_API_URL: url }), undefined, url);
    assert.throws(() => publicConfig({ ...environment, VITE_SUPABASE_URL: url }), undefined, url);
  }
  // Only the publishable key may reach the browser; a service-role or legacy JWT key stops startup.
  for (const key of ['', 'sb_secret_fictional', 'eyJhbGciOiJIUzI1NiJ9.fictional']) {
    assert.throws(() => publicConfig({ ...environment, VITE_SUPABASE_ANON_KEY: key }), undefined, key);
  }
});

test('production frontend serves runtime config, assets and app routes without exposing source or secrets', async () => {
  const root = await mkdtemp(join(tmpdir(), 'webiii-client-'));
  let server;
  try {
    await mkdir(join(root, 'assets'));
    await writeFile(join(root, 'index.html'), '<html>fictional test build</html>');
    await writeFile(join(root, 'assets', 'test.js'), 'console.log("fixture");');
    await writeFile(join(root, 'server.mjs'), 'private source');
    await writeFile(join(root, '.env'), 'SECRET=fixture');
    server = frontendServer(root, environment);
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    const base = `http://127.0.0.1:${server.address().port}`;
    for (const path of ["/","/rooms","/book","/bookings/0f8fad5b-d9cb-469f-a165-70867728950e",
      "/rooms/","/book/","/bookings/0f8fad5b-d9cb-469f-a165-70867728950e/"]) {
      const response = await fetch(base + path);
      assert.equal(response.status, 200, path);
      assert.equal(await response.text(), '<html>fictional test build</html>');
    }
    const config = await fetch(base + '/runtime-config.js');
    assert.equal(config.status, 200);
    assert.equal(config.headers.get('cache-control'), 'no-store');
    assert.equal(config.headers.get('x-content-type-options'), 'nosniff');
    const script = await config.text();
    assert.ok(script.startsWith('window.clubEventsConfig='));
    assert.ok(script.includes(environment.VITE_VENUES_API_URL));
    assert.ok(!script.includes('must-not-be-public'));
    assert.equal((await fetch(base + '/assets/test.js')).status, 200);
    assert.equal((await fetch(base + '/', { method: 'HEAD' })).status, 200);
    for (const method of ['POST', 'PUT', 'DELETE']) assert.equal((await fetch(base + '/', { method })).status, 405, method);
    for (const path of ['/server.mjs', '/.env', '/package.json', '/assets/%2e%2e%2fserver.mjs',
      '/assets/%2e%2e%5cserver.mjs', '/assets/missing.js', ...["/bookings/not-an-id","/unknown","/unknown/","/rooms//"]]) {
      assert.equal((await fetch(base + path)).status, 404, path);
    }
    assert.equal((await fetch(base + '/%ZZ')).status, 400);
  } finally {
    if (server) await new Promise(resolve => server.close(resolve));
    // Created by mkdtemp; contains only this test's fixtures.
    await rm(root, { recursive: true });
  }
});

test('the server refuses to start without valid public settings', async () => {
  assert.throws(() => frontendServer('.', { ...environment, VITE_SUPABASE_ANON_KEY: 'sb_secret_fictional' }));
});
