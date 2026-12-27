import React, { useEffect, useState } from 'react';
import { AbsoluteFill, Img, cancelRender, continueRender, delayRender } from 'remotion';
import type { PerfilId } from '../storyboard/tipos';
import { estiloPerfil } from './estilo';
import type { ColoresIdentidad } from './tipos';

/** Tamaño natural de una imagen (espera a conocerlo antes de dibujar el cuadro). */
const useDimensiones = (url: string) => {
  const [dim, setDim] = useState<{ w: number; h: number } | null>(null);
  const [handle] = useState(() => delayRender(`Midiendo ${url}`));
  useEffect(() => {
    const img = new Image();
    img.onload = () => { setDim({ w: img.naturalWidth, h: img.naturalHeight }); continueRender(handle); };
    img.onerror = () => cancelRender(new Error(`No se pudo cargar la fotografía ${url}`));
    img.src = url;
  }, [url, handle]);
  return dim;
};

/**
 * Fotografía original del producto, ajustada a una caja SIN deformarla: se calcula el tamaño exacto que respeta
 * su proporción (ancho/alto) y se dibuja a ese tamaño, con marco y sombra según el perfil. No se recorta.
 * La ampliación se limita para no pixelar fotos pequeñas.
 */
export const FotoProducto: React.FC<{
  url: string; anchoMax: number; altoMax: number; perfil: PerfilId; colores: ColoresIdentidad; sombraFuerte?: boolean; style?: React.CSSProperties;
}> = ({ url, anchoMax, altoMax, perfil, colores, sombraFuerte = false, style }) => {
  const dim = useDimensiones(url);
  const est = estiloPerfil(perfil);
  if (!dim) return null;
  const escala = Math.min(anchoMax / dim.w, altoMax / dim.h, 2.5);
  const w = Math.round(dim.w * escala), h = Math.round(dim.h * escala);
  const sombra = sombraFuerte
    ? `0 50px 90px ${colores.fondo}e6, 0 18px 30px ${colores.fondo}99`
    : perfil === 'explosivo' || perfil === 'divertido' ? `0 22px 0 ${colores.fondo}88` : `0 30px 60px ${colores.fondo}b3`;
  return (
    <div style={{ width: w, height: h, borderRadius: est.radio, border: est.bordeFoto(colores), boxShadow: sombra, overflow: 'hidden', background: '#fff', flex: 'none', ...style }}>
      <Img src={url} style={{ width: '100%', height: '100%', display: 'block' }} />
    </div>
  );
};

/**
 * La misma fotografía, desenfocada y ampliada, como fondo que armoniza con los colores del producto.
 * Se dibuja pequeña y se escala (más rápido de renderizar que desenfocar a 1080×1920).
 */
export const FondoFoto: React.FC<{ url: string; colores: ColoresIdentidad; opacidad?: number; style?: React.CSSProperties }> = ({ url, colores, opacidad = 0.45, style }) => (
  <AbsoluteFill style={{ overflow: 'hidden' }}>
    <div style={{ position: 'absolute', left: '50%', top: '50%', width: 270, height: 480, marginLeft: -135, marginTop: -240, ...style }}>
      <Img src={url} style={{ width: 270, height: 480, objectFit: 'cover', filter: 'blur(10px) saturate(1.3)', transform: 'scale(4.4)', opacity: opacidad }} />
    </div>
    <AbsoluteFill style={{ background: `linear-gradient(180deg, ${colores.fondo}66 0%, transparent 35%, transparent 65%, ${colores.fondo}99 100%)` }} />
  </AbsoluteFill>
);
