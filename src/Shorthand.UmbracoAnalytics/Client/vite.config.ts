import { defineConfig } from 'vite';

// The backoffice bundle, the tracker script is built separately by vite.tracker.config.ts
export default defineConfig({
  build: {
    lib: {
      entry: 'src/bundle.manifests.ts',
      formats: ['es'],
      fileName: 'shorthand-umbraco-analytics'
    },
    outDir: '../wwwroot/App_Plugins/ShorthandUmbracoAnalytics',
    emptyOutDir: true,
    sourcemap: true,
    rollupOptions: {
      external: [/^@umbraco/]
    }
  }
});
