/**
 * Motion Graphics · movimientos del catálogo (entradas, salidas y cámara). Funciones puras del cuadro actual:
 * el mismo cuadro produce siempre la misma imagen (requisito de Remotion para renderizar en paralelo).
 */
import type React from 'react';
import { Easing, interpolate, spring } from 'remotion';
import type { CamaraId, EntradaId, PerfilId, SalidaId } from '../storyboard/tipos';

const limitar = { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' } as const;

/** Rigidez de los resortes según el perfil: el premium se mueve con más calma, el explosivo rebota más. */
export const resorte = (perfil: PerfilId) =>
  ({
    explosivo: { damping: 9, stiffness: 170, mass: 0.6 },
    divertido: { damping: 8, stiffness: 140, mass: 0.7 },
    cinematico: { damping: 200, stiffness: 60, mass: 1 },
    premium: { damping: 200, stiffness: 80, mass: 1 },
  })[perfil];

/** Estilo de entrada del elemento principal de la escena. */
export const estiloEntrada = (id: EntradaId, frame: number, fps: number, perfil: PerfilId, ancho: number, retraso = 0): React.CSSProperties => {
  const f = frame - retraso;
  const s = spring({ frame: f, fps, config: resorte(perfil) });
  const suave = interpolate(f, [0, 16], [0, 1], { ...limitar, easing: Easing.out(Easing.cubic) });
  switch (id) {
    case 'deslizar_arriba': return { transform: `translateY(${(1 - s) * 260}px)`, opacity: Math.min(1, suave * 2) };
    case 'deslizar_lado': return { transform: `translateX(${(1 - s) * ancho}px)` };
    case 'escala_rebote': return { transform: `scale(${s})` };
    case 'revelado_mascara': return { clipPath: `inset(${(1 - suave) * 100}% 0 0 0 round 40px)` };
    case 'enfoque': return { filter: `blur(${(1 - suave) * 26}px)`, transform: `scale(${1.12 - 0.12 * suave})`, opacity: suave };
    case 'aparecer':
    default: return { opacity: suave };
  }
};

/** Estilo de salida durante los últimos cuadros de la escena. */
export const estiloSalida = (id: SalidaId, frame: number, duracion: number, ancho: number): React.CSSProperties => {
  const n = Math.max(6, Math.min(12, Math.floor(duracion / 4)));
  const k = interpolate(frame, [duracion - n, duracion], [0, 1], { ...limitar, easing: Easing.in(Easing.cubic) });
  if (k === 0) return {};
  switch (id) {
    case 'desvanecer': return { opacity: 1 - k };
    case 'deslizar_arriba': return { transform: `translateY(${-k * 320}px)`, opacity: 1 - k * 0.6 };
    case 'deslizar_lado': return { transform: `translateX(${-k * ancho}px)` };
    case 'escala_salida': return { transform: `scale(${1 - 0.4 * k})`, opacity: 1 - k };
    case 'ninguna':
    default: return {};
  }
};

/**
 * Movimiento de cámara sobre la fotografía. Siempre se mueve la foto completa (escala y traslación),
 * nunca se estira: la proporción original se conserva.
 */
export const estiloCamara = (id: CamaraId, frame: number, duracion: number): { foto: React.CSSProperties; fondo: React.CSSProperties } => {
  const k = interpolate(frame, [0, duracion], [0, 1], { ...limitar, easing: Easing.inOut(Easing.sin) });
  const flota = Math.sin(frame / 18) * 6;
  switch (id) {
    case 'zoom_in': return { foto: { transform: `scale(${0.94 + 0.14 * k})` }, fondo: { transform: `scale(${1.1 + 0.1 * k})` } };
    case 'zoom_out': return { foto: { transform: `scale(${1.1 - 0.14 * k})` }, fondo: { transform: `scale(${1.2 - 0.1 * k})` } };
    case 'paneo_horizontal': return { foto: { transform: `translateX(${-50 + 100 * k}px) scale(1.02)` }, fondo: { transform: `translateX(${40 - 80 * k}px) scale(1.2)` } };
    case 'paneo_vertical': return { foto: { transform: `translateY(${40 - 80 * k}px) scale(1.02)` }, fondo: { transform: `translateY(${-40 + 80 * k}px) scale(1.2)` } };
    case 'parallax': return {
      foto: { transform: `perspective(1800px) rotateY(${-8 + 16 * k}deg) translateX(${-30 + 60 * k}px) translateY(${flota}px)` },
      fondo: { transform: `translateX(${60 - 120 * k}px) scale(1.25)` },
    };
    case 'estatica':
    default: return { foto: { transform: `translateY(${flota}px)` }, fondo: { transform: 'scale(1.15)' } };
  }
};

/** Une transformaciones de varios estilos (las demás propiedades se sobrescriben en orden). */
export const unir = (...estilos: React.CSSProperties[]): React.CSSProperties =>
  estilos.reduce<React.CSSProperties>((a, e) => ({
    ...a, ...e,
    transform: [a.transform, e.transform].filter(Boolean).join(' ') || undefined,
    opacity: a.opacity !== undefined && e.opacity !== undefined ? Number(a.opacity) * Number(e.opacity) : e.opacity ?? a.opacity,
  }), {});
