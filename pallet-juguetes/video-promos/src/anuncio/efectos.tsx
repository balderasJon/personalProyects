/**
 * Motion Graphics · biblioteca de efectos del catálogo (12) y fondo de escena por perfil.
 * Cada efecto tiene una finalidad (ver CatalogoCreativo.cs) y una capa: «fondo» (detrás del producto y los textos)
 * o «frente» (encima, sin tapar el contenido: baja opacidad o solo en los bordes). Todo es determinista.
 */
import React from 'react';
import { AbsoluteFill, interpolate, random, useCurrentFrame, useVideoConfig } from 'remotion';
import { Destello, Explosion, Rayos } from '../componentes/Graficos';
import type { EfectoId, PerfilId } from '../storyboard/tipos';
import type { ColoresIdentidad } from './tipos';

const limitar = { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' } as const;

export const CAPA_EFECTO: Record<EfectoId, 'fondo' | 'frente'> = {
  fondo_dinamico: 'fondo', luces_bokeh: 'fondo', profundidad: 'fondo', rayos: 'fondo', explosion_comic: 'fondo', lineas_velocidad: 'fondo',
  destellos: 'frente', particulas: 'frente', confeti: 'frente', brillo_barrido: 'frente', anillo_pulso: 'frente', vineta: 'frente',
};

type PropsEfecto = { colores: ColoresIdentidad; semilla: string; centroY: number; duracion: number };

// ---------------- Fondo base por perfil ----------------

export const FondoEscena: React.FC<{ perfil: PerfilId; colores: ColoresIdentidad; semilla: string }> = ({ perfil, colores: c, semilla }) => {
  const frame = useCurrentFrame();
  const giro = (random(semilla) * 40 + frame * 0.3) % 360;
  switch (perfil) {
    case 'divertido':
      return (
        <AbsoluteFill style={{ background: `linear-gradient(160deg, ${c.primario} 0%, ${c.secundario} 100%)` }}>
          <AbsoluteFill style={{
            backgroundImage: `radial-gradient(${c.texto}22 18%, transparent 19%)`, backgroundSize: '120px 120px',
            backgroundPosition: `${frame * 1.2}px ${frame * 0.8}px`,
          }} />
        </AbsoluteFill>
      );
    case 'cinematico':
      return (
        <AbsoluteFill style={{ background: c.fondo }}>
          <AbsoluteFill style={{ background: `radial-gradient(ellipse 90% 55% at 50% ${30 + Math.sin(frame / 40) * 4}%, ${c.primario}aa 0%, transparent 70%)` }} />
        </AbsoluteFill>
      );
    case 'premium':
      return (
        <AbsoluteFill style={{ background: `linear-gradient(180deg, ${c.fondo} 0%, ${c.primario} 140%)` }}>
          <AbsoluteFill style={{ backgroundImage: `repeating-linear-gradient(135deg, ${c.acento}0d 0 2px, transparent 2px 46px)`, backgroundPosition: `${frame * 0.4}px 0` }} />
        </AbsoluteFill>
      );
    case 'explosivo':
    default:
      return (
        <AbsoluteFill style={{ background: `radial-gradient(circle at 50% 42%, ${c.primario} 0%, ${c.fondo} 75%)`, overflow: 'hidden' }}>
          <div style={{
            position: 'absolute', left: '50%', top: '42%', width: 2600, height: 2600, marginLeft: -1300, marginTop: -1300, borderRadius: '50%',
            background: `repeating-conic-gradient(from ${giro}deg, ${c.acento}1c 0deg 9deg, transparent 9deg 22.5deg)`,
          }} />
        </AbsoluteFill>
      );
  }
};

// ---------------- Efectos de fondo ----------------

const FondoDinamico: React.FC<PropsEfecto> = ({ colores: c, semilla }) => {
  const frame = useCurrentFrame();
  const { width, height } = useVideoConfig();
  const manchas = [c.secundario, c.acento, c.primario];
  return (
    <AbsoluteFill style={{ overflow: 'hidden' }}>
      {manchas.map((color, i) => {
        const fase = random(`${semilla}-fd-${i}`) * 6.28;
        const x = width * (0.5 + 0.38 * Math.sin(frame / (50 + i * 13) + fase));
        const y = height * (0.45 + 0.3 * Math.cos(frame / (60 + i * 11) + fase));
        return <div key={i} style={{
          position: 'absolute', left: x - 700, top: y - 700, width: 1400, height: 1400, borderRadius: '50%',
          background: `radial-gradient(circle, ${color}55 0%, transparent 65%)`,
        }} />;
      })}
    </AbsoluteFill>
  );
};

const LucesBokeh: React.FC<PropsEfecto> = ({ colores: c, semilla }) => {
  const frame = useCurrentFrame();
  const { width, height } = useVideoConfig();
  return (
    <AbsoluteFill style={{ overflow: 'hidden' }}>
      {new Array(16).fill(0).map((_, i) => {
        const r = random(`${semilla}-b-${i}`);
        const tam = 90 + r * 220;
        const x = random(`${semilla}-bx-${i}`) * width + Math.sin(frame / 50 + i) * 30;
        const y = (random(`${semilla}-by-${i}`) * height - frame * (0.3 + r * 0.6) + height * 2) % (height + 300) - 150;
        const brillo = 0.25 + 0.2 * Math.sin(frame / 20 + i * 1.7);
        return <div key={i} style={{
          position: 'absolute', left: x - tam / 2, top: y - tam / 2, width: tam, height: tam, borderRadius: '50%', opacity: brillo,
          background: `radial-gradient(circle, ${i % 3 ? c.acento : c.texto}aa 0%, ${i % 3 ? c.acento : c.texto}33 45%, transparent 70%)`,
        }} />;
      })}
    </AbsoluteFill>
  );
};

const Profundidad: React.FC<PropsEfecto> = ({ colores: c, centroY }) => (
  <AbsoluteFill>
    <AbsoluteFill style={{ background: `radial-gradient(ellipse 70% 40% at 50% ${(centroY / 1920) * 100}%, transparent 0%, ${c.fondo}99 100%)` }} />
    <div style={{
      position: 'absolute', left: 140, right: 140, top: centroY + 380, height: 120, borderRadius: '50%',
      background: `radial-gradient(ellipse, ${c.fondo}cc 0%, transparent 70%)`,
    }} />
  </AbsoluteFill>
);

const RayosImpacto: React.FC<PropsEfecto> = ({ colores: c, centroY }) => (
  <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'flex-start' }}>
    <div style={{ position: 'absolute', top: centroY, left: '50%', width: 0, height: 0, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
      <Rayos inicio={2} tam={1500} cantidad={22} color={c.acento} />
      <Rayos inicio={14} tam={1200} cantidad={16} color={c.texto} />
    </div>
  </AbsoluteFill>
);

const ExplosionComic: React.FC<PropsEfecto> = ({ colores: c, centroY }) => (
  <div style={{ position: 'absolute', top: centroY, left: '50%', width: 0, height: 0, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
    <Explosion tam={1080} inicio={2} puntas={22} giro={0.25} color={c.acento} borde={c.secundario} style={{ opacity: 0.92 }} />
  </div>
);

const LineasVelocidad: React.FC<PropsEfecto> = ({ colores: c, semilla }) => {
  const frame = useCurrentFrame();
  const { width, height } = useVideoConfig();
  return (
    <AbsoluteFill style={{ overflow: 'hidden' }}>
      {new Array(18).fill(0).map((_, i) => {
        const largo = 220 + random(`${semilla}-l-${i}`) * 420;
        const vel = 38 + random(`${semilla}-lv-${i}`) * 40;
        const y = random(`${semilla}-ly-${i}`) * height;
        const x = width - ((frame * vel + random(`${semilla}-lx-${i}`) * (width + largo)) % (width + largo * 2));
        return <div key={i} style={{
          position: 'absolute', left: x, top: y, width: largo, height: 6 + (i % 3) * 3, borderRadius: 6,
          background: `linear-gradient(90deg, ${i % 2 ? c.texto : c.acento}cc, transparent)`, opacity: 0.55,
        }} />;
      })}
    </AbsoluteFill>
  );
};

// ---------------- Efectos de frente ----------------

const Destellos: React.FC<PropsEfecto> = ({ colores: c, semilla, centroY }) => {
  const { width } = useVideoConfig();
  return (
    <AbsoluteFill>
      {new Array(5).fill(0).map((_, i) => {
        const a = random(`${semilla}-d-${i}`) * Math.PI * 2;
        const r = 330 + random(`${semilla}-dr-${i}`) * 140;
        return <Destello key={i} x={width / 2 + Math.cos(a) * r} y={centroY + Math.sin(a) * r * 1.1} tam={60 + (i % 3) * 25}
          inicio={6 + i * 5} color={i % 2 ? c.acento : c.texto} />;
      })}
    </AbsoluteFill>
  );
};

const Particulas: React.FC<PropsEfecto> = ({ colores: c, semilla }) => {
  const frame = useCurrentFrame();
  const { width, height } = useVideoConfig();
  return (
    <AbsoluteFill>
      {new Array(34).fill(0).map((_, i) => {
        const tam = 5 + random(`${semilla}-p-${i}`) * 10;
        const vel = 0.8 + random(`${semilla}-pv-${i}`) * 1.8;
        const x = random(`${semilla}-px-${i}`) * width + Math.sin(frame / 25 + i) * 18;
        const y = height - ((random(`${semilla}-py-${i}`) * height + frame * vel) % (height + 40));
        return <div key={i} style={{
          position: 'absolute', left: x, top: y, width: tam, height: tam, borderRadius: '50%',
          background: i % 3 ? c.acento : c.texto, opacity: 0.35 + 0.3 * Math.sin(frame / 12 + i), boxShadow: `0 0 ${tam * 2}px ${c.acento}`,
        }} />;
      })}
    </AbsoluteFill>
  );
};

const Confeti: React.FC<PropsEfecto> = ({ colores: c, semilla }) => {
  const frame = useCurrentFrame();
  const { width, height } = useVideoConfig();
  const paleta = [c.acento, c.secundario, c.texto, c.primario];
  // Ráfaga inicial desde arriba y caída continua.
  return (
    <AbsoluteFill>
      {new Array(44).fill(0).map((_, i) => {
        const x = random(`${semilla}-cx-${i}`) * width + Math.sin(frame / 10 + i) * 20;
        const vel = 6 + random(`${semilla}-cv-${i}`) * 9;
        const y = -60 - random(`${semilla}-cy-${i}`) * height * 0.8 + frame * vel;
        if (y > height + 40) return null;
        const tam = 14 + random(`${semilla}-ct-${i}`) * 16;
        return <div key={i} style={{
          position: 'absolute', left: x, top: y, width: tam, height: tam * 0.45, borderRadius: 3, background: paleta[i % paleta.length],
          transform: `rotate(${random(`${semilla}-cr-${i}`) * 360 + frame * (6 + (i % 5))}deg) rotateX(${frame * 9 + i * 30}deg)`, opacity: 0.9,
        }} />;
      })}
    </AbsoluteFill>
  );
};

const BrilloBarrido: React.FC<PropsEfecto> = ({ duracion }) => {
  const frame = useCurrentFrame();
  const { width } = useVideoConfig();
  const pasadas = [10, Math.max(30, duracion - 30)];
  return (
    <AbsoluteFill style={{ overflow: 'hidden', pointerEvents: 'none' }}>
      {pasadas.map((ini, i) => {
        const k = interpolate(frame, [ini, ini + 20], [0, 1], limitar);
        if (k <= 0 || k >= 1) return null;
        return <div key={i} style={{
          position: 'absolute', top: -400, bottom: -400, width: 260, left: -400 + k * (width + 800), transform: 'rotate(18deg)',
          background: 'linear-gradient(90deg, transparent, rgba(255,255,255,.32), transparent)',
        }} />;
      })}
    </AbsoluteFill>
  );
};

const AnilloPulso: React.FC<PropsEfecto> = ({ colores: c, centroY }) => {
  const frame = useCurrentFrame();
  return (
    <div style={{ position: 'absolute', top: centroY, left: '50%', width: 0, height: 0 }}>
      {[0, 10, 20].map((d) => {
        const k = ((frame + 30 - d) % 30) / 30;
        const tam = 260 + k * 640;
        return <div key={d} style={{
          position: 'absolute', left: -tam / 2, top: -tam / 2, width: tam, height: tam, borderRadius: '50%',
          border: `${8 - 6 * k}px solid ${c.acento}`, opacity: (1 - k) * 0.8,
        }} />;
      })}
    </div>
  );
};

const Vineta: React.FC<PropsEfecto> = ({ colores: c }) => (
  <AbsoluteFill style={{ background: `radial-gradient(ellipse 75% 60% at 50% 48%, transparent 55%, ${c.fondo}e6 100%)` }} />
);

const COMPONENTES: Record<EfectoId, React.FC<PropsEfecto>> = {
  fondo_dinamico: FondoDinamico, luces_bokeh: LucesBokeh, profundidad: Profundidad, rayos: RayosImpacto, explosion_comic: ExplosionComic,
  lineas_velocidad: LineasVelocidad, destellos: Destellos, particulas: Particulas, confeti: Confeti, brillo_barrido: BrilloBarrido,
  anillo_pulso: AnilloPulso, vineta: Vineta,
};

/** Dibuja los efectos de una capa. Los ids ya vienen validados; uno desconocido se ignora. */
export const Efectos: React.FC<{ ids: EfectoId[]; capa: 'fondo' | 'frente' } & PropsEfecto> = ({ ids, capa, ...p }) => (
  <>
    {ids.filter((id) => CAPA_EFECTO[id] === capa).map((id) => {
      const C = COMPONENTES[id];
      return C ? <AbsoluteFill key={id} style={{ pointerEvents: 'none' }}><C {...p} semilla={`${p.semilla}-${id}`} /></AbsoluteFill> : null;
    })}
  </>
);
