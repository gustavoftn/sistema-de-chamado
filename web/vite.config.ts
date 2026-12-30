import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    // No desenvolvimento, a tela e a API rodam em portas diferentes.
    proxy: { '/api': 'http://localhost:5080' },
  },
})
