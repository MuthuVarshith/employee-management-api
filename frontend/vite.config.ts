import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      // The API is proxied rather than called cross-origin, so the backend needs no CORS
      // configuration and the browser sees one origin. Override with VITE_API_TARGET if the
      // API is running somewhere else.
      '/api': {
        target: process.env.VITE_API_TARGET ?? 'http://localhost:5073',
        changeOrigin: true,
      },
    },
  },
})
