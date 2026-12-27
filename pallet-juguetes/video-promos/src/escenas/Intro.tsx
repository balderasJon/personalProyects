import React from 'react';
import { AbsoluteFill, Img, interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { Destello, Explosion, Fondo, Rayos } from '../componentes/Graficos';
import { COLORES, FUENTE_TEXTO, FUENTE_TITULO, renglonesAjustados, sombraTexto } from '../tema';

const COLORES_RENGLON = [COLORES.amarillo, COLORES.blanco, COLORES.naranja, COLORES.amarillo];

/** Introducción (~2 s): «¡DESCUBRE NUESTRAS PROMOCIONES!» con explosión, rayos y destellos. */
export const Intro: React.FC<{ texto: string; marca: string; logoUrl: string | null; zonaSuperior: number; zonaInferior: number }> = ({
  texto, marca, logoUrl, zonaSuperior, zonaInferior,
}) => {
  const frame = useCurrentFrame();
  const { fps, width } = useVideoConfig();
  const renglones = renglonesAjustados(texto.toUpperCase(), width - 140, 12, 170, 0.6);
  const logo = spring({ frame: frame - 2, fps, config: { damping: 12 } });
  const sacudida = frame < 14 ? Math.sin(frame * 2.2) * interpolate(frame, [0, 14], [10, 0]) : 0;

  return (
    <AbsoluteFill>
      <Fondo semilla="intro" />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
        <Explosion tam={1250} inicio={0} puntas={22} giro={0.5} color={COLORES.rojo} borde={COLORES.amarillo} />
        <Rayos inicio={3} tam={1500} cantidad={18} />
      </AbsoluteFill>
      <AbsoluteFill style={{ top: zonaSuperior, bottom: zonaInferior, height: 'auto', alignItems: 'center', justifyContent: 'center', gap: 30 }}>
        {(logoUrl || marca) && (
          <div style={{ transform: `scale(${logo})`, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 10 }}>
            {logoUrl && <Img src={logoUrl} style={{ maxWidth: 360, maxHeight: 200, objectFit: 'contain', filter: 'drop-shadow(0 8px 0 rgba(6,16,46,.5))' }} />}
            {marca && !logoUrl && (
              <div style={{ fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: 56, color: COLORES.blanco, textShadow: sombraTexto(COLORES.azulNoche, 4) }}>{marca}</div>
            )}
          </div>
        )}
        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', transform: `translateX(${sacudida}px)` }}>
          {renglones.map((r, i) => {
            const s = spring({ frame: frame - 4 - i * 5, fps, config: { damping: 8, stiffness: 170, mass: 0.6 } });
            return (
              <div key={i} style={{
                fontFamily: FUENTE_TITULO, fontSize: r.tam, lineHeight: 1.02, color: COLORES_RENGLON[i % COLORES_RENGLON.length],
                textShadow: sombraTexto(COLORES.azulNoche, 8), transform: `scale(${s}) rotate(${(i % 2 ? 3 : -3) * (1 - s * 0.6)}deg)`,
                whiteSpace: 'nowrap',
              }}>{r.texto}</div>
            );
          })}
        </div>
      </AbsoluteFill>
      <Destello x={170} y={zonaSuperior + 140} tam={110} inicio={10} />
      <Destello x={width - 160} y={zonaSuperior + 260} tam={90} inicio={14} color={COLORES.amarillo} />
      <Destello x={200} y={1920 - zonaInferior - 120} tam={80} inicio={18} color={COLORES.amarillo} />
      <Destello x={width - 210} y={1920 - zonaInferior - 60} tam={120} inicio={8} />
    </AbsoluteFill>
  );
};
