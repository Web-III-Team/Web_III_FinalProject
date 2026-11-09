import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { OidcClient, WebStorageStateStore, InMemoryWebStorage } from 'oidc-client-ts';
import { safeCallback } from '../src/auth/consentGuard.ts';

const callback = 'http://localhost:5175/oauth/callback';
test('consent accepts only the exact callback origin and path', () => {
  assert.equal(safeCallback(callback + '?code=example&state=example', callback),
    callback + '?code=example&state=example');
  for (const value of ['https://evil.example/oauth/callback', 'http://localhost:5175/other',
    'http://localhost:5176/oauth/callback', 'http://user@localhost:5175/oauth/callback',
    callback + '#token=example']) {
    assert.throws(() => safeCallback(value, callback));
  }
});
function client() {
  return new OidcClient({
    authority: 'https://issuer.example.test', client_id: 'public-client',
    redirect_uri: callback, response_type: 'code', scope: 'openid email profile',
    stateStore: new WebStorageStateStore({ store: new InMemoryWebStorage() }),
    metadata: {
      issuer: 'https://issuer.example.test',
      authorization_endpoint: 'https://issuer.example.test/authorize',
      token_endpoint: 'https://issuer.example.test/token',
      jwks_uri: 'https://issuer.example.test/keys',
    },
  });
}
test('public client uses code flow, random state and S256 PKCE without a secret', async () => {
  const c = client();
  const first = await c.createSigninRequest({});
  const second = await c.createSigninRequest({});
  const params = new URL(first.url).searchParams;
  assert.equal(params.get('response_type'), 'code');
  assert.equal(params.get('code_challenge_method'), 'S256');
  assert.equal(params.get('client_secret'), null);
  assert.equal(params.get('redirect_uri'), callback);
  assert.notEqual(first.state.id, second.state.id);
  assert.ok(first.state.code_verifier.length >= 43);
  assert.equal(params.get('code_challenge'),
    createHash('sha256').update(first.state.code_verifier).digest('base64url'));
});
test('callback with unknown state is rejected before exchanging a code', async () => {
  await assert.rejects(client().processSigninResponse(callback + '?code=fake&state=unknown'));
});
test('callback without state is rejected', async () => {
  await assert.rejects(client().processSigninResponse(callback + '?code=fake'));
});
test('denied authorization is rejected and its state cannot be reused', async () => {
  const c = client();
  const request = await c.createSigninRequest({});
  const response = callback + '?error=access_denied&state=' + request.state.id;
  await assert.rejects(c.processSigninResponse(response));
  await assert.rejects(c.readSigninResponseState(response));
});

