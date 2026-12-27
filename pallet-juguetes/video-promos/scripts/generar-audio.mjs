// Genera por síntesis (código propio, sin muestras de terceros) la música y los efectos incluidos:
//   public/audio/musica.wav  · pista alegre de 16 s a 120 BPM que se repite en bucle
//   public/audio/whoosh.wav  · transición      public/audio/pop.wav     · aparición del precio
//   public/audio/destello.wav · brillo intro   public/audio/tada.wav    · cierre
//   public/audio/impacto.wav · golpe grave     public/audio/clic.wav    · botón      public/audio/subida.wav · tensión
//   public/audio/musica-<pista>.wav · una pista por perfil del anuncio: energica (128 BPM), cinematica (90),
//     alegre (120, la misma de musica.wav) y elegante (100). Las usa la composición «Anuncio».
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
  wav('musica-alegre.wav', m);
}

{
  // impacto: golpe grave con cola de ruido
  const d = new Float32Array(Math.round(0.7 * SR)); let prev = 0;
  for (let i = 0; i < d.length; i++) {
    const t = i / SR, r = ruido(), hp = r - prev; prev = r;
    d[i] = Math.sin(2 * Math.PI * (38 * t + (110 / 14) * (1 - Math.exp(-t * 14)))) * Math.exp(-t * 6) + hp * 0.25 * Math.exp(-t * 30);
  }
  wav('impacto.wav', d);
}
{
  // clic: transitorio corto y brillante
  const d = new Float32Array(Math.round(0.08 * SR));
  for (let i = 0; i < d.length; i++) { const t = i / SR; d[i] = (Math.sin(2 * Math.PI * 2400 * t) * 0.6 + ruido() * 0.4) * Math.exp(-t * 120); }
  wav('clic.wav', d);
}
{
  // subida: barrido ascendente con ruido que crece (tensión antes de un revelado)
  const dur = 0.8, d = new Float32Array(Math.round(dur * SR)); let fase = 0, y = 0;
  for (let i = 0; i < d.length; i++) {
    const t = i / SR, k = t / dur; fase += 2 * Math.PI * (200 * Math.pow(6, k)) / SR; y += (0.05 + 0.3 * k) * (ruido() - y);
    d[i] = (Math.sin(fase) * 0.5 + y * 0.6) * k * k * Math.min(1, (dur - t) * 60);
  }
  wav('subida.wav', d);
}

// ---------------- Pistas por perfil ----------------
/** Pista en bucle de 8 compases: bombo, caja, platillo, bajo, acordes y arpegio según el estilo. */
function pista(nombre, { bpm, acordes, bombo, caja, hat, bajo, acorde, arpegio, pad }) {
  const beat = 60 / bpm, compases = 8, m = new Float32Array(Math.round(compases * 4 * beat * SR));
  const ruidoAgudo = (g, dec) => { let prev = 0; return (t) => { const r = ruido(); const v = r - prev; prev = r; return v * Math.exp(-t * dec) * g; }; };
  for (let c = 0; c < compases; c++) {
    const [raizN, ...tonos] = acordes[c % acordes.length];
    const t0 = c * 4 * beat;
    if (pad) sumar(m, t0, 4 * beat, (t) => tonos.reduce((a, n) => a + Math.sin(2 * Math.PI * nota(n) * t) + 0.3 * Math.sin(2 * Math.PI * nota(n) * 2.003 * t), 0)
      * pad * Math.min(1, t / (1.2 * beat)) * Math.min(1, (4 * beat - t) / (0.6 * beat)), true);
    for (let b = 0; b < 4; b++) {
      const tb = t0 + b * beat;
      if (bombo.includes(b)) sumar(m, tb, 0.4, (t) => Math.sin(2 * Math.PI * (42 * t + (80 / 16) * (1 - Math.exp(-t * 16)))) * Math.exp(-t * 6.5) * 0.9, true);
      if (caja && caja.pos.includes(b)) sumar(m, tb, 0.25, ruidoAgudo(caja.g, caja.dec), true);
      if (hat) for (let s = 0; s < 4; s++) if (hat.pasos.includes(s)) sumar(m, tb + s * beat / 4, 0.06, ruidoAgudo(hat.g * (s === 2 ? 1 : 0.5), 80), true);
      if (bajo) for (let e = 0; e < bajo.notas; e++) {
        const f = nota(raizN + (bajo.octava && e % 2 ? 12 : 0)), dur = beat / bajo.notas;
        sumar(m, tb + e * dur, dur, (t) => { let v = 0; for (let h = 1; h <= 5; h++) v += Math.sin(2 * Math.PI * f * h * t) / (h * h); return v * bajo.g * Math.exp(-t * 4) * Math.min(1, t * 300); }, true);
      }
      if (acorde && acorde.pos.includes(b)) sumar(m, tb + (acorde.contra ? beat / 2 : 0), acorde.dur * beat, (t) => tonos.reduce((a, n) => {
        const f = nota(n); return a + Math.sin(2 * Math.PI * f * t) + Math.sin(4 * Math.PI * f * t) * 0.15;
      }, 0) * acorde.g * Math.exp(-t * acorde.dec) * Math.min(1, t * 150), true);
    }
    if (arpegio) for (let s = 0; s < 4 * arpegio.porTiempo; s++) {
      const n = tonos[arpegio.patron[s % arpegio.patron.length]] + 12;
      sumar(m, t0 + s * beat / arpegio.porTiempo, 0.3, (t) => Math.sin(2 * Math.PI * nota(n) * t) * Math.exp(-t * arpegio.dec) * arpegio.g, true);
    }
  }
  wav(nombre, m);
}
// Enérgica: La menor – Fa – Do – Sol, bombo en los cuatro tiempos, arpegio rápido.
pista('musica-energica.wav', {
  bpm: 128, acordes: [[45, 64, 69, 72], [41, 65, 69, 72], [48, 64, 67, 72], [43, 62, 67, 71]], bombo: [0, 1, 2, 3],
  caja: { pos: [1, 3], g: 0.45, dec: 18 }, hat: { pasos: [0, 1, 2, 3], g: 0.2 }, bajo: { notas: 4, octava: true, g: 0.24 },
  acorde: { pos: [0, 1, 2, 3], contra: true, dur: 0.4, g: 0.06, dec: 14 }, arpegio: { porTiempo: 4, patron: [0, 1, 2, 1], g: 0.055, dec: 20 },
});
// Cinemática: Re menor – Si bemol – Fa – Do, colchón sostenido, golpes graves en 1 y 3, pulso de corcheas.
pista('musica-cinematica.wav', {
  bpm: 90, acordes: [[38, 62, 65, 69], [34, 62, 65, 70], [41, 60, 65, 69], [36, 60, 64, 67]], bombo: [0, 2],
  caja: { pos: [3], g: 0.18, dec: 9 }, hat: null, bajo: { notas: 2, octava: false, g: 0.2 },
  acorde: null, arpegio: { porTiempo: 2, patron: [0, 2, 1, 2], g: 0.045, dec: 6 }, pad: 0.03,
});
// Elegante: Fa maj7 – Mi m7 – Re m7 – Do maj7, piano eléctrico suave, golpe de aro en 2 y 4.
pista('musica-elegante.wav', {
  bpm: 100, acordes: [[41, 64, 65, 69, 72], [40, 62, 64, 67, 71], [38, 60, 62, 65, 69], [36, 59, 60, 64, 67]], bombo: [0, 2],
  caja: { pos: [1, 3], g: 0.12, dec: 45 }, hat: { pasos: [2], g: 0.12 }, bajo: { notas: 1, octava: false, g: 0.22 },
  acorde: { pos: [0, 2], contra: false, dur: 1.8, g: 0.05, dec: 2.2 }, arpegio: null, pad: 0.012,
});

if (existsSync(path.join(dir, 'musica.wav'))) process.stdout.write(`Audio generado en ${dir}\n`);
