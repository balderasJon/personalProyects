import React from 'react';
import { AbsoluteFill, interpolate, random, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { COLORES } from '../tema';

/** Fondo azul oscuro con rayos de sol girando y confeti suave. */
export const Fondo: React.FC<{ semilla?: string; tono?: 'azul' | 'rojo' }> = ({ semilla = 'fondo', tono = 'azul' }) => {
  const frame = useCurrentFrame();
  const giro = frame * 0.25;
  const base = tono === 'rojo' ? [COLORES.rojoOscuro, COLORES.rojo] : [COLORES.azulNoche, COLORES.azulMedio];
  return (
    <AbsoluteFill style={{ background: `radial-gradient(circle at 50% 42%, ${base[1]} 0%, ${base[0]} 72%)`, overflow: 'hidden' }}>
      <div
        style={{
          position: 'absolute', left: '50%', top: '42%', width: 2400, height: 2400, marginLeft: -1200, marginTop: -1200,
          background: `repeating-conic-gradient(from ${giro}deg, rgba(255,214,10,.10) 0deg 9deg, rgba(255,255,255,0) 9deg 22.5deg)`,
          borderRadius: '50%',
        }}
      />
      <Confeti semilla={semilla} />
    </AbsoluteFill>
  );
};

const PALETA = [COLORES.amarillo, COLORES.naranja, COLORES.rojo, COLORES.blanco];

/** Confeti determinista (misma imagen en cada render) que cae despacio. */
export const Confeti: React.FC<{ semilla: string; cantidad?: number }> = ({ semilla, cantidad = 26 }) => {
  const frame = useCurrentFrame();
  const { width, height } = useVideoConfig();
  return (
    <AbsoluteFill>
      {new Array(cantidad).fill(0).map((_, i) => {
        const x = random(`${semilla}-x-${i}`) * width;
        const vel = 1.2 + random(`${semilla}-v-${i}`) * 2.2;
        const y = ((random(`${semilla}-y-${i}`) * height + frame * vel) % (height + 80)) - 40;
        const tam = 10 + random(`${semilla}-t-${i}`) * 16;
        const rot = random(`${semilla}-r-${i}`) * 360 + frame * (2 + i % 4);
        return (
          <div
            key={i}
            style={{
              position: 'absolute', left: x, top: y, width: tam, height: tam * 0.45, borderRadius: 3,
              background: PALETA[i % PALETA.length], opacity: 0.55, transform: `rotate(${rot}deg)`,
            }}
          />
        );
      })}
    </AbsoluteFill>
  );
};

const estrellaPuntos = (puntas: number, rExt: number, rInt: number, cx: number, cy: number) =>
  new Array(puntas * 2).fill(0).map((_, i) => {
    const r = i % 2 === 0 ? rExt : rInt;
    const a = (Math.PI * i) / puntas - Math.PI / 2;
    return `${cx + r * Math.cos(a)},${cy + r * Math.sin(a)}`;
  }).join(' ');

/** Explosión tipo cómic (estrella de muchas puntas) que aparece con rebote y gira. */
export const Explosion: React.FC<{
  tam: number; inicio?: number; color?: string; borde?: string; puntas?: number; giro?: number; style?: React.CSSProperties;
}> = ({ tam, inicio = 0, color = COLORES.amarillo, borde = COLORES.naranja, puntas = 16, giro = 0.4, style }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = spring({ frame: frame - inicio, fps, config: { damping: 9, stiffness: 140, mass: 0.7 } });
  return (
    <svg width={tam} height={tam} viewBox="0 0 200 200"
      style={{ position: 'absolute', transform: `scale(${s}) rotate(${frame * giro}deg)`, overflow: 'visible', ...style }}>
      <polygon points={estrellaPuntos(puntas, 100, 74, 100, 100)} fill={borde} />
      <polygon points={estrellaPuntos(puntas, 88, 64, 100, 100)} fill={color} />
    </svg>
  );
};

/** Rayos que salen disparados desde el centro (efecto de impacto). */
export const Rayos: React.FC<{ inicio: number; tam: number; color?: string; cantidad?: number; style?: React.CSSProperties }> = ({
  inicio, tam, color = COLORES.amarillo, cantidad = 14, style,
}) => {
  const frame = useCurrentFrame() - inicio;
  if (frame < 0 || frame > 22) return null;
  const avance = interpolate(frame, [0, 18], [0.25, 1], { extrapolateRight: 'clamp' });
  const opacidad = interpolate(frame, [0, 4, 22], [0, 1, 0]);
  return (
    <svg width={tam} height={tam} viewBox="-100 -100 200 200" style={{ position: 'absolute', opacity: opacidad, overflow: 'visible', ...style }}>
      {new Array(cantidad).fill(0).map((_, i) => {
        const a = (2 * Math.PI * i) / cantidad;
        const r1 = 40 * avance, r2 = 100 * avance;
        return <line key={i} x1={r1 * Math.cos(a)} y1={r1 * Math.sin(a)} x2={r2 * Math.cos(a)} y2={r2 * Math.sin(a)}
          stroke={i % 2 ? COLORES.blanco : color} strokeWidth={i % 2 ? 3 : 5} strokeLinecap="round" />;
      })}
    </svg>
  );
};

/** Destello de cuatro puntas que titila. */
export const Destello: React.FC<{ x: number; y: number; tam: number; inicio: number; color?: string }> = ({ x, y, tam, inicio, color = COLORES.blanco }) => {
  const frame = useCurrentFrame() - inicio;
  if (frame < 0) return null;
  const escala = interpolate(Math.sin(frame / 4.5), [-1, 1], [0.35, 1]) * interpolate(frame, [0, 6], [0, 1], { extrapolateRight: 'clamp' });
  return (
    <svg width={tam} height={tam} viewBox="-50 -50 100 100"
      style={{ position: 'absolute', left: x - tam / 2, top: y - tam / 2, transform: `scale(${escala}) rotate(${frame * 2}deg)` }}>
      <path d="M0,-50 C6,-10 10,-6 50,0 C10,6 6,10 0,50 C-6,10 -10,6 -50,0 C-10,-6 -6,-10 0,-50 Z" fill={color} />
    </svg>
  );
};
