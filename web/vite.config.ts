import path from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { '@': path.resolve(__dirname, 'src') },
  },
  server: {
    port: 5173,
    // Em desenvolvimento, /api vai para a API .NET local (mesmo caminho que o Nginx usa em produção).
    proxy: { '/api': 'http://localhost:5100' },
  },
})
