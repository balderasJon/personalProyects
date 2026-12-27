// Empaqueta el reproductor del editor de anuncios (reproductor/reproductor.tsx) para la aplicación web.
// Salida: dist/reproductor/{reproductor.js, reproductor.css, fuentes/*}. Lo ejecuta «npm install» (postinstall)
// y se puede repetir con «npm run reproductor». esbuild ya viene con @remotion/bundler (no es una dependencia nueva).
import { build } from 'esbuild';
import { rmSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const raiz = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const salida = path.join(raiz, 'dist', 'reproductor');
rmSync(salida, { recursive: true, force: true });
const r = await build({
  entryPoints: { reproductor: path.join(raiz, 'reproductor', 'reproductor.tsx') },
  outdir: salida,
  bundle: true,
  minify: true,
  format: 'iife',
  target: ['es2020'],
  jsx: 'automatic',
  loader: { '.woff2': 'file', '.woff': 'file' },
  assetNames: 'fuentes/[name]-[hash]',
  define: { 'process.env.NODE_ENV': '"production"' },
  legalComments: 'eof',
  logLevel: 'warning',
  metafile: true,
});
const kb = Object.entries(r.metafile.outputs).filter(([f]) => /\.(js|css)$/.test(f)).map(([f, o]) => `${path.basename(f)} ${(o.bytes / 1024).toFixed(0)} KB`);
console.log('Reproductor listo:', kb.join(', '));
