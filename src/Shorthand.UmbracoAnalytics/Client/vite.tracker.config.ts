import { defineConfig } from 'vite';

// The tracker is a tiny standalone script embedded in the assembly and served from the configured endpoint path
export default defineConfig({
  publicDir: false,
  build: {
    lib: {
      entry: 'src/tracker/index.ts',
      formats: ['iife'],
      name: 'shorthandUmbracoAnalytics',
      fileName: () => 'tracker.js'
    },
    outDir: '../Resources',
    emptyOutDir: false,
    sourcemap: false,
    minify: true,
    target: 'es2020'
  }
});
