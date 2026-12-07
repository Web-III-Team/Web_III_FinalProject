import { copyFile } from 'node:fs/promises';
await copyFile(new URL('../server.mjs', import.meta.url), new URL('../dist/server.mjs', import.meta.url));
