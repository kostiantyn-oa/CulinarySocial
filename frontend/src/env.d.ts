/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Google OAuth Client ID (з .env.local; не секрет, але в Git не зберігаємо) */
  readonly VITE_GOOGLE_CLIENT_ID?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
