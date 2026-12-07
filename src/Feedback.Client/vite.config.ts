import { loadEnv } from 'vite';
import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => ({
  plugins: [react()],
  // 5174 standalone; the Aspire AppHost assigns its own port through PORT.
  server: { port: Number(loadEnv(mode, process.cwd(), '').PORT || 5174), strictPort: true },
  test: { environment: 'jsdom', include: ['tests/**/*.test.ts'] },
}));
