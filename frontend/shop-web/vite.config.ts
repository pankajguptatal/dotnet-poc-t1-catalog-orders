import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true, // fail if 5173 is taken instead of silently moving to another port
    // The browser only talks to :5173; Vite forwards /api/* to the .NET API, so no CORS is needed in dev.
    proxy: { '/api': 'http://localhost:5080' },
  },
  test: {
    environment: 'jsdom', // a simulated browser, so components can render inside Node
    setupFiles: './src/test/setupTests.ts',
  },
});
