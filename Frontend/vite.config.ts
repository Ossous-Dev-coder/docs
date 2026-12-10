import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), 'DOCS_')
  const target = new URL(env.DOCS_API_URL || 'https://localhost:7134')
  const proxy = {
    '/api': {
      target: target.origin,
      changeOrigin: true,
      secure: !['localhost', '127.0.0.1', '[::1]'].includes(target.hostname),
    },
  }

  return {
    plugins: [react(), tailwindcss()],
    server: { proxy },
    preview: { proxy },
  }
})
