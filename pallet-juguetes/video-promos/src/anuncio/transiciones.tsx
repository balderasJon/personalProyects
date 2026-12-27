/**
 * Transiciones del catálogo → presentaciones de @remotion/transitions (ya instalado).
 * «zoom» y «destello» son propias (CSS simple, sin shaders, para que rendericen igual en cualquier equipo).
 */
import React from 'react';
import { AbsoluteFill, interpolate } from 'remotion';
import { linearTiming, springTiming, type TransitionPresentation, type TransitionPresentationComponentProps, type TransitionTiming } from '@remotion/transitions';
import { fade } from '@remotion/transitions/fade';
import { slide } from '@remotion/transitions/slide';
import { wipe } from '@remotion/transitions/wipe';
import { iris } from '@remotion/transitions/iris';
import type { TransicionId } from '../storyboard/tipos';

type Vacias = Record<string, never>;

const Zoom: React.FC<TransitionPresentationComponentProps<Vacias>> = ({ children, presentationDirection, presentationProgress: p }) => {
  const saliendo = presentationDirection === 'exiting';
  const escala = saliendo ? 1 + 0.6 * p : 0.75 + 0.25 * p;
  const opacidad = saliendo ? interpolate(p, [0.4, 1], [1, 0], { extrapolateLeft: 'clamp' }) : interpolate(p, [0, 0.6], [0, 1], { extrapolateRight: 'clamp' });
  return <AbsoluteFill style={{ transform: `scale(${escala})`, opacity: opacidad }}>{children}</AbsoluteFill>;
};

const Destello: React.FC<TransitionPresentationComponentProps<Vacias>> = ({ children, presentationDirection, presentationProgress: p }) => {
  const visible = presentationDirection === 'exiting' ? p < 0.5 : p >= 0.5;
  const blanco = 1 - Math.abs(2 * p - 1);
  return (
    <AbsoluteFill>
      <AbsoluteFill style={{ opacity: visible ? 1 : 0 }}>{children}</AbsoluteFill>
      <AbsoluteFill style={{ background: '#fff', opacity: blanco * 0.75 }} />
    </AbsoluteFill>
  );
};

const propia = (component: React.FC<TransitionPresentationComponentProps<Vacias>>): TransitionPresentation<Vacias> => ({ component, props: {} });

// eslint-disable-next-line @typescript-eslint/no-explicit-any
export const presentacion = (id: TransicionId, ancho: number, alto: number): TransitionPresentation<any> | null => {
  switch (id) {
    case 'fundido': return fade();
    case 'deslizar': return slide({ direction: 'from-right' });
    case 'barrido': return wipe({ direction: 'from-top-left' });
    case 'circular': return iris({ width: ancho, height: alto });
    case 'zoom': return propia(Zoom);
    case 'destello': return propia(Destello);
    case 'corte':
    default: return null;
  }
};

export const tiempo = (id: TransicionId, cuadros: number): TransitionTiming =>
  id === 'deslizar' || id === 'barrido' ? springTiming({ config: { damping: 200 }, durationInFrames: cuadros }) : linearTiming({ durationInFrames: cuadros });
