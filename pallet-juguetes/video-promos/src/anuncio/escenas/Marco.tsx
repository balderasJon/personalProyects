import React from 'react';
import { AbsoluteFill, Img, interpolate, useCurrentFrame, useVideoConfig } from 'remotion';
import type { EscenaStoryboard } from '../../storyboard/tipos';
import { Efectos, FondoEscena } from '../efectos';
import { FondoFoto } from '../FotoProducto';
import { estiloCamara, estiloEntrada, estiloSalida, unir } from '../movimiento';
import type { ProductoAnuncio, PropsAnuncio } from '../tipos';

/** Datos que recibe cada escena del catálogo. */
export type PropsEscena = {
  escena: EscenaStoryboard;
  producto: ProductoAnuncio | null;
  fotoUrl: string | null;
  anuncio: PropsAnuncio;
  /** Duración de la escena en cuadros (incluye el traslape de la transición). */
  duracion: number;
};

/** Área útil de la escena: entre las zonas seguras del formato y con margen lateral. */
export const useArea = (anuncio: PropsAnuncio) => {
  const { width, height } = useVideoConfig();
  const arriba = anuncio.zonaSuperior, abajo = height - anuncio.zonaInferior;
  return { ancho: width - 140, arriba, abajo, alto: abajo - arriba, width, height };
};

/** Estilo de entrada + salida del bloque principal (con retraso opcional para escalonar). */
export const useEntradaSalida = (p: PropsEscena, retraso = 0) => {
  const frame = useCurrentFrame();
  const { fps, width } = useVideoConfig();
  return unir(
    estiloEntrada(p.escena.entrada, frame, fps, p.anuncio.storyboard.perfil, width, retraso),
    estiloSalida(p.escena.salida, frame, p.duracion, width),
  );
};

/** Estilos de cámara para la foto y su fondo difuso. */
export const useCamara = (p: PropsEscena) => estiloCamara(p.escena.camara, useCurrentFrame(), p.duracion);

/**
 * Capas comunes de toda escena: fondo del perfil → foto difusa (si hay) → efectos de fondo → contenido → efectos de frente.
 * El contenido se dibuja dentro de la zona segura.
 */
export const Marco: React.FC<{ p: PropsEscena; centroY: number; children: React.ReactNode; fondoFoto?: boolean }> = ({ p, centroY, children, fondoFoto = true }) => {
  const { anuncio, escena, fotoUrl, duracion } = p;
  const colores = anuncio.identidad.colores;
  const camara = useCamara(p);
  const semilla = escena.id;
  const comunes = { colores, semilla, centroY, duracion };
  return (
    <AbsoluteFill style={{ overflow: 'hidden' }}>
      <FondoEscena perfil={anuncio.storyboard.perfil} colores={colores} semilla={semilla} />
      {fondoFoto && fotoUrl && <FondoFoto url={fotoUrl} colores={colores} style={camara.fondo}
        opacidad={anuncio.storyboard.perfil === 'premium' || anuncio.storyboard.perfil === 'cinematico' ? 0.32 : 0.4} />}
      <Efectos ids={escena.efectos} capa="fondo" {...comunes} />
      <AbsoluteFill style={{ top: anuncio.zonaSuperior, bottom: anuncio.zonaInferior, height: 'auto' }}>{children}</AbsoluteFill>
      <Efectos ids={escena.efectos} capa="frente" {...comunes} />
      <LogoEsquina p={p} />
    </AbsoluteFill>
  );
};

/**
 * Logo pequeño en la esquina superior derecha, dentro de la zona segura, cuando la identidad lo pide.
 * No aparece en el gancho (atención total al mensaje) ni en el cierre (ahí el logo es protagonista).
 */
const LogoEsquina: React.FC<{ p: PropsEscena }> = ({ p }) => {
  const frame = useCurrentFrame();
  const { identidad, zonaSuperior } = p.anuncio;
  if (!identidad.logoEnEscenas || !identidad.logoUrl || p.escena.tipo === 'hook' || p.escena.tipo === 'cierre_marca') return null;
  const opacidad = interpolate(frame, [0, 10], [0, 0.92], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  return (
    <Img src={identidad.logoUrl} style={{
      position: 'absolute', top: zonaSuperior + 24, right: 40, maxWidth: 170, maxHeight: 100, objectFit: 'contain', opacity: opacidad,
      filter: `drop-shadow(0 4px 10px ${identidad.colores.fondo}cc)`,
    }} />
  );
};
