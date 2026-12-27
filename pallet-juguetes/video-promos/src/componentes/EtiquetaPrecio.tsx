import React from 'react';
import { interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { COLORES, FUENTE_TEXTO, FUENTE_TITULO, formatoPesos, sombraTexto } from '../tema';
import { Explosion, Rayos } from './Graficos';

/**
 * Etiqueta de precio llamativa. Muestra el precio de la BD en MXN; si la BD trae un precio de comparación,
 * lo muestra tachado arriba con su origen («Antes» para una promoción vigente, «En tiendas» para el precio de referencia).
 * No calcula porcentajes de descuento.
 */
export const EtiquetaPrecio: React.FC<{
  precio: number; precioAnterior: number | null; tipoPrecioAnterior: 'anterior' | 'tiendas' | null; inicio: number;
}> = ({ precio, precioAnterior, tipoPrecioAnterior, inicio }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const pop = spring({ frame: frame - inicio, fps, config: { damping: 7, stiffness: 160, mass: 0.6 } });
  const latido = 1 + 0.035 * Math.sin(Math.max(0, frame - inicio - 18) / 5);
  const texto = formatoPesos(precio);
  const tam = texto.length <= 6 ? 150 : texto.length <= 8 ? 128 : 108;
  const anterior = precioAnterior !== null && precioAnterior > precio;
  const aparece = interpolate(frame - inicio, [10, 18], [0, 1], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });

  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 6 }}>
      {anterior && (
        <div style={{
          position: 'relative', zIndex: 2, opacity: aparece, transform: `translateY(${(1 - aparece) * 20}px)`, fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: 44,
          color: COLORES.blanco, display: 'flex', gap: 14, alignItems: 'baseline', textShadow: sombraTexto(COLORES.azulNoche, 3),
          background: 'rgba(6,16,46,.72)', borderRadius: 999, padding: '0 26px',
        }}>
          <span>{tipoPrecioAnterior === 'tiendas' ? 'En tiendas' : 'Antes'}</span>
          <span style={{ position: 'relative' }}>
            {formatoPesos(precioAnterior)}
            <span style={{ position: 'absolute', left: -6, right: -6, top: '52%', height: 7, background: COLORES.rojo, transform: 'rotate(-8deg)', borderRadius: 4 }} />
          </span>
        </div>
      )}
      <div style={{ position: 'relative', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        <Explosion tam={330} inicio={inicio} puntas={18} giro={0.6} color={COLORES.amarillo} borde={COLORES.naranja} style={{ opacity: 0.95 }} />
        <Rayos inicio={inicio + 2} tam={620} />
        <div style={{
          position: 'relative', transform: `scale(${pop * latido}) rotate(-4deg)`,
          background: `linear-gradient(180deg, ${COLORES.rojo} 0%, ${COLORES.rojoOscuro} 100%)`,
          border: `8px solid ${COLORES.blanco}`, borderRadius: 40, padding: '4px 46px 0', boxShadow: '0 18px 0 rgba(6,16,46,.55)',
          display: 'flex', alignItems: 'baseline', gap: 14,
        }}>
          <span style={{ fontFamily: FUENTE_TITULO, fontSize: tam, lineHeight: 1.12, color: COLORES.amarillo, textShadow: sombraTexto(COLORES.azulNoche, 5) }}>
            {texto}
          </span>
          <span style={{ fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: 40, color: COLORES.blanco }}>MXN</span>
        </div>
      </div>
    </div>
  );
};
