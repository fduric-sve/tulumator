import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  // The server serves the built app, so everything is one service.
  build: { outDir: '../server/wwwroot', emptyOutDir: true },
  // `npm --prefix web run dev` gives hot reload against a server already running on :5000.
  server: { host: true, proxy: { '/hub': { target: 'http://localhost:5000', ws: true } } },
})
