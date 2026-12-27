// Servicio de renderizado (lado Node). Lo ejecuta el backend (Servicios/Videos/RenderizadorVideos.cs):
//   node scripts/render.mjs --entrada <trabajo.json> --salida <video.mp4> [--escala 0.5]
// trabajo.json = { composicion, props }. Exportación: MP4, H.264, 30 FPS, 1080×1920 (9:16), yuv420p.
// Escribe en stdout líneas «ETAPA …», «PROGRESO 0.00-1.00», «DURACION seg», «VERIFICACION {json}» y, si falla, «ERROR …».
// VERIFICACION: lo que realmente quedó en el MP4 (ffprobe incluido en Remotion); el backend lo compara con lo esperado.
import { bundle } from '@remotion/bundler';
import { renderMedia, selectComposition } from '@remotion/renderer';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { createRequire } from 'node:module';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const raiz = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const arg = (n, def) => { const i = process.argv.indexOf('--' + n); return i > 0 ? process.argv[i + 1] : def; };
const decir = (s) => process.stdout.write(s + '\n');
// Opcional: Chrome ya instalado (equipos sin internet al renderizar). Si no se indica, Remotion usa el que descargó «remotion browser ensure».
const navegador = process.env.REMOTION_BROWSER || undefined;

/** Huella del código fuente: si no cambió, se reutiliza el bundle anterior (ahorra ~20 s por video). */
function huella() {
  const h = createHash('sha1');
  const recorrer = (d) => {
    for (const f of readdirSync(d).sort()) {
      const r = path.join(d, f);
      const st = statSync(r);
      if (st.isDirectory()) recorrer(r); else h.update(r + st.size + st.mtimeMs);
    }
  };
  for (const d of ['src', 'public']) if (existsSync(path.join(raiz, d))) recorrer(path.join(raiz, d));
  h.update(readFileSync(path.join(raiz, 'package.json')));
  return h.digest('hex').slice(0, 16);
}

async function obtenerBundle() {
  const cache = path.join(raiz, '.cache', 'bundle');
  const marca = path.join(raiz, '.cache', 'bundle.huella');
  const actual = huella();
  if (existsSync(path.join(cache, 'index.html')) && existsSync(marca) && readFileSync(marca, 'utf8') === actual) return cache;
  decir('ETAPA Preparando composiciones');
  rmSync(cache, { recursive: true, force: true });
  mkdirSync(path.dirname(cache), { recursive: true });
  const salida = await bundle({ entryPoint: path.join(raiz, 'src', 'index.ts'), outDir: cache, publicDir: path.join(raiz, 'public') });
  writeFileSync(marca, actual);
  return salida;
}

/**
 * Mide el MP4 generado con «remotion ffprobe» (el ffprobe que trae Remotion; no requiere instalar nada):
 * resolución, cuadros por segundo, códecs, formato de color y duración de video y audio.
 */
function verificar(archivo, esperadoSeg) {
  try { return medir(archivo, esperadoSeg); } catch (e) { return { error: String(e?.message ?? e).split('\n')[0], esperadoSeg }; }
}

function medir(archivo, esperadoSeg) {
  // El ejecutable «remotion» de @remotion/cli (se ubica por su package.json, que el paquete sí exporta).
  const pkg = createRequire(import.meta.url).resolve('@remotion/cli/package.json');
  const cli = path.join(path.dirname(pkg), JSON.parse(readFileSync(pkg, 'utf8')).bin.remotion);
  const r = spawnSync(process.execPath, [cli, 'ffprobe', '-v', 'error',
    '-show_entries', 'stream=codec_type,codec_name,width,height,r_frame_rate,pix_fmt,color_space,sample_rate,channels,start_time,duration',
    '-show_entries', 'format=duration', '-of', 'json', archivo], { cwd: raiz, encoding: 'utf8', maxBuffer: 4 * 1024 * 1024 });
  if (r.status !== 0) return { error: (r.stderr || 'ffprobe no respondió').split('\n')[0], esperadoSeg };
  const datos = JSON.parse(r.stdout.slice(r.stdout.indexOf('{')));
  const v = datos.streams.find((s) => s.codec_type === 'video') ?? {};
  const a = datos.streams.find((s) => s.codec_type === 'audio') ?? null;
  const [num, den] = String(v.r_frame_rate ?? '0/1').split('/').map(Number);
  return {
    esperadoSeg,
    video: { codec: v.codec_name, ancho: v.width, alto: v.height, fps: den ? num / den : 0, pixeles: v.pix_fmt, color: v.color_space ?? null, inicio: Number(v.start_time ?? 0), duracion: Number(v.duration ?? 0) },
    audio: a && { codec: a.codec_name, muestreo: Number(a.sample_rate), canales: a.channels, inicio: Number(a.start_time ?? 0), duracion: Number(a.duration ?? 0) },
    duracion: Number(datos.format?.duration ?? 0),
  };
}

async function main() {
  const entrada = arg('entrada');
  const salida = arg('salida');
  const escala = Number(arg('escala', '1'));
  if (!entrada || !salida) throw new Error('Uso: render.mjs --entrada trabajo.json --salida video.mp4 [--escala 0.5]');
  const { composicion, props } = JSON.parse(readFileSync(entrada, 'utf8'));
  if (!Array.isArray(props?.productos) || props.productos.length === 0) throw new Error('El trabajo no trae juguetes.');

  const serveUrl = await obtenerBundle();
  decir('ETAPA Abriendo composición');
  const comp = await selectComposition({ serveUrl, id: composicion, inputProps: props, browserExecutable: navegador });
  decir(`DURACION ${(comp.durationInFrames / comp.fps).toFixed(1)}`);

  decir('ETAPA Renderizando');
  let ultimo = -1;
  await renderMedia({
    composition: comp,
    serveUrl,
    codec: 'h264',
    pixelFormat: 'yuv420p',
    imageFormat: 'jpeg',
    jpegQuality: escala < 1 ? 70 : 90,
    crf: escala < 1 ? 28 : 18,
    scale: escala,
    audioCodec: 'aac',
    enforceAudioTrack: true, // siempre hay pista AAC (silenciosa si el video no lleva sonido): exportación uniforme
    outputLocation: salida,
    inputProps: props,
    overwrite: true,
    colorSpace: 'bt709',
    concurrency: Math.max(2, Math.min(8, os.cpus().length - 1)),
    timeoutInMilliseconds: 60000,
    chromiumOptions: { gl: process.env.REMOTION_GL || 'angle' },
    browserExecutable: navegador,
    onProgress: ({ progress, stitchStage }) => {
      const p = Math.floor(progress * 100);
      if (p !== ultimo) { ultimo = p; decir(`PROGRESO ${progress.toFixed(3)}`); }
      if (stitchStage === 'muxing') decir('ETAPA Uniendo audio y video');
    },
  });
  decir('PROGRESO 1');
  decir('ETAPA Verificando el archivo');
  decir('VERIFICACION ' + JSON.stringify(verificar(salida, comp.durationInFrames / comp.fps)));
  decir('ETAPA Listo');
}

main().catch((e) => {
  decir('ERROR ' + String(e?.message ?? e).split('\n')[0]);
  console.error(e?.stack ?? e);
  process.exit(1);
});
