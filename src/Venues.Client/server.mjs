import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { resolve, sep, extname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

// The only values this client ever exposes to the browser. All are public.
const keys = ['VITE_SUPABASE_URL', 'VITE_SUPABASE_ANON_KEY', 'VITE_VENUES_API_URL'];

// Client-side routes that render the single-page app (BrowserRouter). One trailing
// slash is accepted (/rooms/ works like /rooms); React Router matches both forms.
const entryRoute = pathname => {
  const route = pathname.length > 1 && pathname.endsWith('/') ? pathname.slice(0, -1) : pathname;
  return ['/', '/rooms', '/book'].includes(route) || /^\/bookings\/[0-9a-fA-F-]{36}$/.test(route);
};

export function publicConfig(environment) {
  const config = Object.fromEntries(keys.map(key => [key, environment[key]?.trim() ?? '']));
  for (const key of keys.filter(key => key.endsWith('_URL'))) {
    let url;
    try { url = new URL(config[key]); } catch { throw new Error(`Configure ${key} with an HTTPS origin.`); }
    if (url.protocol !== 'https:' || url.username || url.password || url.search || url.hash || url.pathname !== '/')
      throw new Error(`Configure ${key} with an HTTPS origin.`);
  }
  // Only the Supabase publishable key may reach a browser; anything else (a service-role key) stops startup.
  if (!config.VITE_SUPABASE_ANON_KEY.startsWith('sb_publishable_'))
    throw new Error('Configure the public identity settings before starting the production client.');
  return config;
}

// Serves the production build plus /runtime-config.js. Never proxies arbitrary URLs or serializes the process
// environment; only the public keys above.
export function frontendServer(root, environment) {
  const config = publicConfig(environment);
  const directory = resolve(root);
  const types = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8',
    '.css': 'text/css; charset=utf-8', '.svg': 'image/svg+xml', '.png': 'image/png', '.ico': 'image/x-icon' };
  return createServer(async (request, response) => {
    response.setHeader('X-Content-Type-Options', 'nosniff');
    response.setHeader('Referrer-Policy', 'no-referrer');
    response.setHeader('Cache-Control', 'no-store');
    if (!['GET', 'HEAD'].includes(request.method)) {
      response.writeHead(405, { Allow: 'GET, HEAD' }).end(); return;
    }
    let pathname;
    try { pathname = decodeURIComponent(new URL(request.url, 'http://localhost').pathname); }
    catch { response.writeHead(400).end(); return; }
    if (pathname === '/runtime-config.js') {
      response.writeHead(200, { 'Content-Type': types['.js'] });
      response.end(request.method === 'HEAD' ? undefined :
        `window.clubEventsConfig=${JSON.stringify(config).replaceAll('<', '\\u003c')};`);
      return;
    }
    // Only the app's routes and Vite's asset directory are served. Dotfiles, server source, package files and path
    // traversal are never served.
    const entry = entryRoute(pathname);
    const filename = resolve(directory, entry ? 'index.html' : '.' + pathname);
    if (!entry && (!pathname.startsWith('/assets/') || pathname.includes('..') || pathname.includes('\\')
        || pathname.includes('\0') || !filename.startsWith(directory + sep))) {
      response.writeHead(404).end(); return;
    }
    try {
      const body = await readFile(filename);
      response.writeHead(200, { 'Content-Type': types[extname(filename)] ?? 'application/octet-stream' });
      response.end(request.method === 'HEAD' ? undefined : body);
    } catch { response.writeHead(404).end(); }
  });
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  const root = fileURLToPath(new URL('.', import.meta.url));
  frontendServer(root, process.env).listen(Number(process.env.PORT || 8080), '0.0.0.0');
}
