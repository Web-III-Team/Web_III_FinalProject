import { defineConfig } from 'vitest/config';

export default defineConfig({
  server: { host: 'localhost', port: 5175, strictPort: true },
  test: { environment: 'jsdom', include: ['tests/**/*.test.ts', 'tests/**/*.test.tsx'] },
});
