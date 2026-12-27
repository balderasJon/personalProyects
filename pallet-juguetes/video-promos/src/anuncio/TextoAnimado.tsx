import React from 'react';
import { Easing, interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { renglonesAjustados } from '../tema';
import type { AnimacionTextoId, PerfilId } from '../storyboard/tipos';
import { estiloPerfil } from './estilo';
import { resorte } from './movimiento';
import type { ColoresIdentidad } from './tipos';

const limitar = { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' } as const;

/**
 * Texto principal con las animaciones del catálogo. Ajusta el tamaño para que cada renglón quepa en el ancho
 * (nunca se sale del encuadre) y alterna el color de énfasis por renglón.
 */
export const TextoAnimado: React.FC<{
  texto: string; animacion: AnimacionTextoId; perfil: PerfilId; colores: ColoresIdentidad;
  ancho: number; tamMax: number; maxCar?: number; inicio?: number; enfasis?: boolean; tipografia?: string;
}> = ({ texto, animacion, perfil, colores, ancho, tamMax, maxCar = 14, inicio = 0, enfasis = true, tipografia }) => {
  const frame = useCurrentFrame() - inicio;
  const { fps } = useVideoConfig();
  const est = estiloPerfil(perfil, tipografia);
  const t = est.mayusculas ? texto.toLocaleUpperCase('es-MX') : texto;
  const renglones = renglonesAjustados(t, ancho, maxCar, tamMax, est.proporcion + est.espaciado / 100);
  const config = resorte(perfil);
  let palabra = 0;
  const totalCar = t.length;
  const visibles = Math.floor(interpolate(frame, [0, Math.max(8, totalCar * 1.4)], [0, totalCar], limitar));
  let car = 0;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
      {renglones.map((r, i) => {
        const color = enfasis && i % 2 === 1 ? colores.acento : colores.texto;
        const base: React.CSSProperties = {
          fontFamily: est.fuenteTitulo, fontWeight: est.pesoTitulo, fontSize: r.tam, lineHeight: 1.08, letterSpacing: est.espaciado,
          color, textShadow: est.sombra(colores, Math.max(3, Math.round(r.tam / 18))), whiteSpace: 'nowrap', textAlign: 'center',
        };
        if (animacion === 'palabra_a_palabra') {
          return (
            <div key={i} style={{ ...base, display: 'flex', gap: r.tam * 0.28 }}>
              {r.texto.split(' ').map((p, j) => {
                const s = spring({ frame: frame - (palabra++) * 4, fps, config });
                return <span key={j} style={{ display: 'inline-block', opacity: Math.min(1, s * 1.5), transform: `translateY(${(1 - s) * 60}px) scale(${0.6 + 0.4 * s})` }}>{p}</span>;
              })}
            </div>
          );
        }
        if (animacion === 'rebote') {
          const s = spring({ frame: frame - i * 5, fps, config: { damping: 8, stiffness: 170, mass: 0.6 } });
          return <div key={i} style={{ ...base, transform: `scale(${s}) rotate(${(1 - s) * (i % 2 ? 8 : -8)}deg)` }}>{r.texto}</div>;
        }
        if (animacion === 'mascara') {
          const k = interpolate(frame - i * 5, [0, 14], [0, 1], { ...limitar, easing: Easing.out(Easing.cubic) });
          return (
            <div key={i} style={{ overflow: 'hidden', paddingTop: r.tam * 0.3, marginTop: -r.tam * 0.3, paddingBottom: r.tam * 0.12, marginBottom: -r.tam * 0.12 }}>
              <div style={{ ...base, transform: `translateY(${(1 - k) * 110}%)` }}>{r.texto}</div>
            </div>
          );
        }
        if (animacion === 'maquina') {
          const desde = car;
          car += r.texto.length + 1;
          const n = Math.max(0, Math.min(r.texto.length, visibles - desde));
          const cursor = visibles >= desde && visibles < desde + r.texto.length + 1 && Math.floor(frame / 8) % 2 === 0;
          return (
            <div key={i} style={{ ...base, position: 'relative' }}>
              <span>{r.texto.slice(0, n)}</span>
              <span style={{ opacity: 0 }}>{r.texto.slice(n)}</span>
              {cursor && <span style={{ position: 'absolute', marginLeft: -r.tam * 0.3, color: colores.acento }}>|</span>}
            </div>
          );
        }
        const k = interpolate(frame - i * 3, [0, 12], [0, 1], limitar);
        return <div key={i} style={{ ...base, opacity: k }}>{r.texto}</div>;
      })}
    </div>
  );
};
