import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  return {
    plugins: [react()],
    server: {
      // 5175 standalone; the Aspire AppHost assigns its own port through PORT.
      port: Number(env.PORT || 5175),
      strictPort: true,
      proxy: {
        '/api/clubs': { target: env.CLUBS_API_TARGET || 'http://localhost:5101', rewrite: (path) => path.replace(/^\/api\/clubs/, '') },
        '/api/events': { target: env.EVENTS_API_TARGET || 'http://localhost:5102', rewrite: (path) => path.replace(/^\/api\/events/, '') },
      },
    },
  };
});
