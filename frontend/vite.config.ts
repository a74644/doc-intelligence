import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      // In dev, forward /api requests to the running .NET API
      '/api': {
        target: 'http://localhost:5175',
        changeOrigin: true,
      },
    },
  },
  build: {
    // Output directly into the API's wwwroot so `dotnet run` serves it
    outDir: '../src/DocIntelligence.API/wwwroot',
    emptyOutDir: true,
  },
})
