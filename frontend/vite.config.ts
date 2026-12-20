import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  // Адреса бекенда з launchSettings.json (профіль https). Можна перевизначити у .env.local
  const apiTarget = env.VITE_API_PROXY_TARGET || 'https://localhost:7180'

  return {
    plugins: [react()],
    build: {
      // Єдиний великий chunk — TinyMCE (~500 КБ gzip): вантажиться лише в редакторі, коли відкрито секцію «Тексти»
      chunkSizeWarningLimit: 2000,
      rolldownOptions: {
        output: {
          // Бібліотеки окремими chunk-ами: кешуються браузером між релізами
          codeSplitting: {
            groups: [
              { name: 'mui', test: /node_modules[\\/](@mui|@emotion)[\\/]/ },
              { name: 'react', test: /node_modules[\\/](react|react-dom|react-router|react-router-dom|scheduler)[\\/]/ },
            ],
          },
        },
      },
    },
    server: {
      port: 5173,
      strictPort: true, // якщо порт зайнятий — помилка, а не інший порт (Google OAuth прив'язаний до 5173)
      proxy: {
        // Браузер бачить один origin (localhost:5173), тому httpOnly cookie працюють без CORS
        '/api': {
          target: apiTarget,
          secure: false, // dev-сертифікат ASP.NET Node.js не перевіряє
        },
        // Завантажені зображення роздає бекенд (статичні файли)
        '/uploads': {
          target: apiTarget,
          secure: false,
        },
      },
    },
  }
})
