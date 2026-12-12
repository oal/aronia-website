import node from "@astrojs/node";
import { defineConfig } from "astro/config";

// Every page renders on demand (the catch-all resolves the path through the Query API), on Node in production
// (`npm run build && npm start`). PORT comes from Aspire or aronia dev. `site` is the public URL, for the sitemap.
export default defineConfig({
  site: "https://aronia.olav.it",
  output: "server",
  adapter: node({ mode: "standalone" }),
  server: { port: Number(process.env["PORT"] ?? 4321) },
});
