import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// The dev server forwards /api, so the browser sees one origin and needs no CORS
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { "/api": "http://localhost:5080" },
  },
});
