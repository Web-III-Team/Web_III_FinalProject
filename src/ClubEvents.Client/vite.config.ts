import { loadEnv } from 'vite';
import { defineConfig } from 'vitest/config';

export default defineConfig(({ mode }) => ({
  server: { host: 'localhost', port: Number(loadEnv(mode, '.', 'PORT').PORT || 5175), strictPort: true },
  test: { environment: 'jsdom', include: ['tests/**/*.test.ts', 'tests/**/*.test.tsx'] },
}));
