// Genera por síntesis (código propio, sin muestras de terceros) la música y los efectos incluidos:
//   public/audio/musica.wav  · pista alegre de 16 s a 120 BPM que se repite en bucle
//   public/audio/whoosh.wav  · transición      public/audio/pop.wav     · aparición del precio
//   public/audio/destello.wav · brillo intro   public/audio/tada.wav    · cierre
// Al ser audio generado aquí mismo, se puede usar con fines comerciales sin licencias externas.
// Se ejecuta solo con `npm install` (postinstall) o con `npm run audio`.
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const SR = 44100;
const dir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', 'public', 'audio');
mkdirSync(dir, { recursive: true });

let semilla = 12345;
const ruido = () => { semilla = (semilla * 1103515245 + 12345) & 0x7fffffff; return semilla / 0x3fffffff - 1; };
const nota = (n) => 440 * Math.pow(2, (n - 69) / 12); // MIDI → Hz

function wav(nombre, datos) {
  let pico = 0;
  for (const v of datos) pico = Math.max(pico, Math.abs(v));
  const k = pico > 0 ? 0.89 / pico : 1;
  const buf = Buffer.alloc(44 + datos.length * 2);
  buf.write('RIFF', 0); buf.writeUInt32LE(36 + datos.length * 2, 4); buf.write('WAVE', 8);
  buf.write('fmt ', 12); buf.writeUInt32LE(16, 16); buf.writeUInt16LE(1, 20); buf.writeUInt16LE(1, 22);
  buf.writeUInt32LE(SR, 24); buf.writeUInt32LE(SR * 2, 28); buf.writeUInt16LE(2, 32); buf.writeUInt16LE(16, 34);
  buf.write('data', 36); buf.writeUInt32LE(datos.length * 2, 40);
  datos.forEach((v, i) => buf.writeInt16LE(Math.round(Math.tanh(v * k * 1.1) * 32767 * 0.95), 44 + i * 2));
  writeFileSync(path.join(dir, nombre), buf);
}

/** Suma una función f(t) en el búfer desde el segundo `inicio` durante `dur` segundos (con vuelta al inicio si es bucle). */
function sumar(buf, inicio, dur, f, bucle = false) {
  const i0 = Math.round(inicio * SR), n = Math.round(dur * SR);
  for (let i = 0; i < n; i++) {
    let j = i0 + i;
    if (j >= buf.length) { if (!bucle) break; j %= buf.length; }
    buf[j] += f(i / SR);
  }
}

// ---------------- Efectos ----------------
{
  // whoosh: ruido con filtro que se abre y se cierra
  const d = new Float32Array(Math.round(0.55 * SR)); let y = 0;
  for (let i = 0; i < d.length; i++) {
    const t = i / d.length, env = Math.sin(Math.PI * t) ** 2, a = 0.02 + 0.25 * Math.sin(Math.PI * t);
    y += a * (ruido() - y); d[i] = y * env;
  }
  wav('whoosh.wav', d);
}
{
  // pop: tono que cae rápido
  const d = new Float32Array(Math.round(0.18 * SR)); let fase = 0;
  for (let i = 0; i < d.length; i++) {
    const t = i / SR; fase += 2 * Math.PI * (180 + 900 * Math.exp(-t * 40)) / SR;
    d[i] = Math.sin(fase) * Math.exp(-t * 22) * Math.min(1, t * 400);
  }
  wav('pop.wav', d);
}
{
  // destello: campanitas agudas escalonadas
  const d = new Float32Array(Math.round(0.9 * SR));
  [88, 93, 96, 100, 105].forEach((n, k) => sumar(d, k * 0.07, 0.6, (t) => (Math.sin(2 * Math.PI * nota(n) * t) + 0.3 * Math.sin(4 * Math.PI * nota(n) * t)) * Math.exp(-t * 9)));
  wav('destello.wav', d);
}
{
  // tada: acorde mayor ascendente (Do mayor)
  const d = new Float32Array(Math.round(1.6 * SR));
  [60, 64, 67, 72].forEach((n, k) => sumar(d, k * 0.06, 1.4, (t) => {
    const f = nota(n); let v = 0;
    for (let h = 1; h <= 7; h += 2) v += Math.sin(2 * Math.PI * f * h * t) / h; // onda cuadrada suave
    return v * 0.5 * Math.exp(-t * 2.2) * Math.min(1, t * 60);
  }));
  wav('tada.wav', d);
}

// ---------------- Música ----------------
{
  const bpm = 120, beat = 60 / bpm, compases = 8, dur = compases * 4 * beat;
  const m = new Float32Array(Math.round(dur * SR));
  // Do – Sol – Lam – Fa (I–V–vi–IV), un compás cada uno, dos vueltas.
  const acordes = [[48, 64, 67, 72], [43, 62, 67, 71], [45, 64, 69, 72], [41, 65, 69, 72]];
  for (let c = 0; c < compases; c++) {
    const [raizN, ...tonos] = acordes[c % 4];
    const t0 = c * 4 * beat;
    for (let b = 0; b < 4; b++) {
      const tb = t0 + b * beat;
      // bombo en cada tiempo
      sumar(m, tb, 0.35, (t) => Math.sin(2 * Math.PI * (45 * t + (75 / 18) * (1 - Math.exp(-t * 18)))) * Math.exp(-t * 7) * 0.9, true);
      // palmada en 2 y 4
      if (b % 2 === 1) { let prev = 0; sumar(m, tb, 0.22, (t) => { const r = ruido(); const v = r - prev; prev = r; return v * Math.exp(-t * 22) * 0.35; }, true); }
      // hi-hat en los contratiempos y semicorcheas suaves
      for (let s = 0; s < 4; s++) {
        let prev = 0; const fuerte = s === 2;
        sumar(m, tb + s * beat / 4, 0.05, (t) => { const r = ruido(); const v = r - prev; prev = r; return v * Math.exp(-t * 80) * (fuerte ? 0.22 : 0.08); }, true);
      }
      // bajo en corcheas (raíz y octava)
      for (let e = 0; e < 2; e++) {
        const f = nota(raizN + (e === 1 && b % 2 === 1 ? 12 : 0));
        sumar(m, tb + e * beat / 2, beat / 2, (t) => {
          let v = 0; for (let h = 1; h <= 6; h++) v += Math.sin(2 * Math.PI * f * h * t) / h;
          return v * 0.22 * Math.exp(-t * 5) * Math.min(1, t * 300);
        }, true);
      }
      // acorde en el contratiempo
      sumar(m, tb + beat / 2, 0.22, (t) => tonos.reduce((a, n) => {
        const f = nota(n); return a + (Math.sin(2 * Math.PI * f * t) + Math.sin(6 * Math.PI * f * t) / 9);
      }, 0) * 0.07 * Math.exp(-t * 12) * Math.min(1, t * 200), true);
    }
    // arpegio brillante en semicorcheas
    for (let s = 0; s < 16; s++) {
      const n = tonos[[0, 1, 2, 1][s % 4]] + 12;
      sumar(m, t0 + s * beat / 4, 0.2, (t) => Math.sin(2 * Math.PI * nota(n) * t) * Math.exp(-t * 18) * 0.06, true);
    }
  }
  wav('musica.wav', m);
}

if (existsSync(path.join(dir, 'musica.wav'))) process.stdout.write(`Audio generado en ${dir}\n`);
