// Prueba de humo del generador (Fase 8): renderiza de verdad un anuncio corto con render.mjs y comprueba el archivo.
//
//   npm run prueba            (≈ 1 minuto; usa el mismo Chrome Headless Shell y la misma configuración que la aplicación)
//
// 1. Anuncio de 5 escenas con una foto de control generada aquí (PNG de 1200 × 800, sin archivos externos ni internet).
//    Se exporta a media resolución y se verifica: 540 × 960, 30 FPS, H.264 yuv420p, BT.709, audio AAC y la misma duración
//    en audio y video.
// 2. El mismo anuncio con un texto que no se leería: el render debe negarse con el motivo («Calidad: …»).
//
// No necesita la aplicación ni la base de datos. Sale con código 1 si algo no cumple.
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { deflateSync } from 'node:zlib';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const carpeta = mkdtempSync(path.join(tmpdir(), 'prueba-humo-'));
let fallas = 0;
const revisar = (ok, texto) => { console.log(`${ok ? 'OK   ' : 'FALLA'} ${texto}`); if (!ok) fallas++; };

// ---------- Foto de control: fondo blanco y círculo rojo centrado (PNG sin librerías) ----------
function crc32(buf) {
  let c = ~0;
  for (const b of buf) { c ^= b; for (let k = 0; k < 8; k++) c = (c >>> 1) ^ (0xedb88320 & -(c & 1)); }
  return ~c >>> 0;
}
function bloque(tipo, datos) {
  const t = Buffer.from(tipo, 'ascii');
  const largo = Buffer.alloc(4); largo.writeUInt32BE(datos.length);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(Buffer.concat([t, datos])));
  return Buffer.concat([largo, t, datos, crc]);
}
function fotoControl(ancho = 1200, alto = 800) {
  const filas = Buffer.alloc((ancho * 3 + 1) * alto);
  for (let y = 0; y < alto; y++) {
    const o = y * (ancho * 3 + 1);
    for (let x = 0; x < ancho; x++) {
      const dentro = (x - ancho / 2) ** 2 + (y - alto / 2) ** 2 < 300 ** 2;
      filas.set(dentro ? [214, 40, 40] : [255, 255, 255], o + 1 + x * 3);
    }
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(ancho, 0); ihdr.writeUInt32BE(alto, 4); ihdr[8] = 8; ihdr[9] = 2;
  const png = Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    bloque('IHDR', ihdr), bloque('IDAT', deflateSync(filas)), bloque('IEND', Buffer.alloc(0))]);
  return 'data:image/png;base64,' + png.toString('base64');
}

// ---------- Anuncio de prueba (mismo contrato que arma ArmadorAnuncio en la aplicación) ----------
const escena = (id, tipo, duracionSeg, extra) => ({
  id, tipo, duracionSeg, productoId: null, fotoId: null, textoPrincipal: '', textoSecundario: '', animacionTexto: 'rebote',
  entrada: 'escala_rebote', salida: 'ninguna', camara: 'estatica', transicion: 'fundido', efectos: [], sonidos: [], ...extra,
});
const props = (gancho) => ({
  formato: 'instagram_reels', zonaSuperior: 220, zonaInferior: 420,
  storyboard: {
    version: 1, tipoAnuncio: 'producto_individual', perfil: 'divertido', titulo: 'Prueba de humo', duracionSeg: 8.2,
    musica: { pista: 'alegre', volumen: 0.4 },
    escenas: [
      escena('h', 'hook', 1.5, { textoPrincipal: gancho, efectos: ['rayos'], sonidos: ['impacto'] }),
      escena('x', 'exhibicion', 2, { productoId: 'p1', fotoId: 'f1', textoPrincipal: 'Pelota de control', camara: 'zoom_in', sonidos: ['whoosh'] }),
      escena('p', 'precio', 2, { productoId: 'p1', fotoId: 'f1', textoPrincipal: 'Precio especial', efectos: ['confeti'], sonidos: ['pop'] }),
      escena('l', 'llamado', 2, { textoPrincipal: '¡Escríbenos!', efectos: ['anillo_pulso'], sonidos: ['clic'] }),
      escena('c', 'cierre_marca', 2.2, { transicion: 'corte', animacionTexto: 'mascara', entrada: 'aparecer', sonidos: ['tada'] }),
    ],
    cta: { texto: 'Envíanos un mensaje', textoSecundario: '', canal: 'mensaje_directo' },
  },
  productos: [{ id: 'p1', nombre: 'Pelota de control', categoria: 'Deportes', precio: 199, precioAnterior: 299, tipoPrecioAnterior: 'tiendas',
    fotos: [{ id: 'f1', url: fotoControl() }] }],
  identidad: { nombre: 'Prueba', logoUrl: null, tipografia: 'jugueton', estiloCierre: 'tarjeta', logoEnEscenas: false,
    colores: { fondo: '#06102E', primario: '#16307A', secundario: '#E63946', acento: '#FFD60A', texto: '#FFFFFF' },
    contacto: { telefono: '', whatsApp: '5512345678', facebook: '', instagram: '', tikTok: '' } },
  audio: { musicaPropiaUrl: null, efectos: true },
});

function renderizar(nombre, p) {
  const entrada = path.join(carpeta, nombre + '.json');
  const salida = path.join(carpeta, nombre + '.mp4');
  writeFileSync(entrada, JSON.stringify({ composicion: 'Anuncio', props: p }));
  const r = spawnSync(process.execPath, [path.join(aqui, 'render.mjs'), '--entrada', entrada, '--salida', salida, '--escala', '0.5'],
    { cwd: path.join(aqui, '..'), encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const lineas = (r.stdout || '').split('\n');
  const v = lineas.find((l) => l.startsWith('VERIFICACION '));
  const error = lineas.find((l) => l.startsWith('ERROR '));
  return { codigo: r.status, salida, verificacion: v ? JSON.parse(v.slice(13)) : null, error: error?.slice(6) ?? (r.stderr || '').trim().split('\n').pop() };
}

try {
  const inicio = Date.now();
  console.log('1. Render de un anuncio de 5 escenas a media resolución…');
  const a = renderizar('anuncio', props('¡Mira esto!'));
  revisar(a.codigo === 0 && existsSync(a.salida), `render terminado (${((Date.now() - inicio) / 1000).toFixed(0)} s)${a.codigo === 0 ? '' : ': ' + a.error}`);
  const m = a.verificacion;
  if (m?.video) {
    const v = m.video, au = m.audio;
    revisar(v.ancho === 540 && v.alto === 960, `resolución ${v.ancho}×${v.alto}`);
    revisar(Math.abs(v.fps - 30) < 0.01, `${v.fps} FPS`);
    revisar(v.codec === 'h264' && v.pixeles === 'yuv420p', `video ${v.codec} ${v.pixeles}`);
    revisar(v.color == null || v.color === 'bt709', `espacio de color ${v.color ?? 'sin indicar'}`);
    revisar(Math.abs(v.duracion - m.esperadoSeg) <= 0.1 + 1 / 30, `duración ${v.duracion.toFixed(2)} s (esperada ${m.esperadoSeg.toFixed(2)} s)`);
    revisar(au?.codec === 'aac', `audio ${au?.codec ?? 'ausente'} ${au ? au.muestreo / 1000 + ' kHz' : ''}`);
    revisar(au != null && Math.abs(au.duracion - v.duracion) <= 0.1 && Math.abs(au.inicio - v.inicio) <= 0.1,
      `audio y video sincronizados (diferencia ${au ? Math.abs(au.duracion - v.duracion).toFixed(3) : '?'} s)`);
  } else revisar(false, 'medición del archivo: ' + (m?.error ?? 'sin datos'));

  console.log('2. Un texto que no se leería debe detener el render…');
  const b = renderizar('ilegible', props('Superextraordinariamenteincreíble'));
  revisar(b.codigo !== 0 && !existsSync(b.salida) && /Calidad:/.test(b.error ?? ''), `render rechazado: ${b.error ?? 'sin motivo'}`);
} finally {
  rmSync(carpeta, { recursive: true, force: true });
}
console.log(fallas === 0 ? '\nPrueba de humo correcta.' : `\n${fallas} comprobación(es) fallaron.`);
process.exit(fallas === 0 ? 0 : 1);
