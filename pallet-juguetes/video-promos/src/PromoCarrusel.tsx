import React, { useEffect, useState } from 'react';
import { AbsoluteFill, Html5Audio, Sequence, continueRender, delayRender, interpolate, staticFile, useVideoConfig } from 'remotion';
import { TransitionSeries, springTiming } from '@remotion/transitions';
import type { TransitionPresentation } from '@remotion/transitions';
import { slide } from '@remotion/transitions/slide';
import { wipe } from '@remotion/transitions/wipe';
import { flip } from '@remotion/transitions/flip';
import { clockWipe } from '@remotion/transitions/clock-wipe';
import { Intro } from './escenas/Intro';
import { EscenaProducto } from './escenas/EscenaProducto';
import { Cierre } from './escenas/Cierre';
import { ALTO, ANCHO, FPS, type PropsVideo } from './tipos';
import { FUENTE_TEXTO, FUENTE_TITULO } from './tema';

/** Duraciones en cuadros. Cada escena dura su tiempo visible + la transición, que se traslapa con la siguiente. */
export const TRANSICION = 14;
export const INTRO = 2 * FPS;
export const CIERRE = 3 * FPS;
export const cuadrosProducto = (seg: number) => Math.round(seg * FPS);
export const duracionTotal = (p: PropsVideo) => INTRO + p.productos.length * cuadrosProducto(p.segundosPorProducto) + CIERRE;

// Transiciones dinámicas que se alternan entre juguetes.
// eslint-disable-next-line @typescript-eslint/no-explicit-any
const transicion = (i: number): TransitionPresentation<any> => {
  switch (i % 5) {
    case 0: return slide({ direction: 'from-right' });
    case 1: return wipe({ direction: 'from-bottom-left' });
    case 2: return flip({ direction: 'from-right', perspective: 2200 });
    case 3: return clockWipe({ width: ANCHO, height: ALTO });
    default: return slide({ direction: 'from-bottom' });
  }
};

/** Espera a que las fuentes (incluidas en el proyecto, licencia OFL) estén listas antes de dibujar. */
const useFuentes = () => {
  const [handle] = useState(() => delayRender('Cargando fuentes'));
  useEffect(() => {
    const titulo = FUENTE_TITULO.split(',')[0];
    const texto = FUENTE_TEXTO.split(',')[0];
    Promise.all([document.fonts.load(`400 100px ${titulo}`), document.fonts.load(`800 100px ${texto}`)])
      .catch(() => undefined)
      .finally(() => continueRender(handle));
  }, [handle]);
};

export const PromoCarrusel: React.FC<PropsVideo> = (props) => {
  useFuentes();
  const { durationInFrames } = useVideoConfig();
  const porProducto = cuadrosProducto(props.segundosPorProducto);
  const { audio, productos } = props;
  const musica = audio.musica ? audio.musicaUrl ?? staticFile('audio/musica.wav') : null;
  // Momento en que empieza cada juguete (para los efectos de sonido).
  const inicios = productos.map((_, i) => INTRO + i * porProducto);

  return (
    <AbsoluteFill style={{ backgroundColor: '#06102E' }}>
      <TransitionSeries>
        <TransitionSeries.Sequence durationInFrames={INTRO + TRANSICION}>
          <Intro texto={props.textos.intro} marca={props.marca.nombre} logoUrl={props.marca.logoUrl}
            zonaSuperior={props.zonaSuperior} zonaInferior={props.zonaInferior} />
        </TransitionSeries.Sequence>
        {productos.map((p, i) => (
          <React.Fragment key={p.id + '-' + i}>
            <TransitionSeries.Transition presentation={transicion(i)} timing={springTiming({ config: { damping: 200 }, durationInFrames: TRANSICION })} />
            <TransitionSeries.Sequence durationInFrames={porProducto + TRANSICION}>
              <EscenaProducto producto={p} indice={i} etiqueta={props.etiqueta} marca={props.marca.nombre}
                zonaSuperior={props.zonaSuperior} zonaInferior={props.zonaInferior} />
            </TransitionSeries.Sequence>
          </React.Fragment>
        ))}
        <TransitionSeries.Transition presentation={slide({ direction: 'from-bottom' })} timing={springTiming({ config: { damping: 200 }, durationInFrames: TRANSICION })} />
        <TransitionSeries.Sequence durationInFrames={CIERRE}>
          <Cierre props={props} />
        </TransitionSeries.Sequence>
      </TransitionSeries>

      {musica && (
        <Html5Audio src={musica} loop
          volume={(f) => audio.volumenMusica * interpolate(f, [0, 12, durationInFrames - 30, durationInFrames], [0, 1, 1, 0], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' })} />
      )}
      {audio.efectos && (
        <>
          <Sequence from={0} durationInFrames={30}><Html5Audio src={staticFile('audio/destello.wav')} volume={0.7} /></Sequence>
          <Sequence from={2} durationInFrames={20}><Html5Audio src={staticFile('audio/pop.wav')} volume={0.6} /></Sequence>
          {inicios.map((ini, i) => (
            <React.Fragment key={i}>
              <Sequence from={Math.max(0, ini - 4)} durationInFrames={20}><Html5Audio src={staticFile('audio/whoosh.wav')} volume={0.55} /></Sequence>
              <Sequence from={ini + 16} durationInFrames={20}><Html5Audio src={staticFile('audio/pop.wav')} volume={0.7} /></Sequence>
            </React.Fragment>
          ))}
          <Sequence from={Math.max(0, durationInFrames - CIERRE - 4)} durationInFrames={20}><Html5Audio src={staticFile('audio/whoosh.wav')} volume={0.55} /></Sequence>
          <Sequence from={durationInFrames - CIERRE + 4} durationInFrames={45}><Html5Audio src={staticFile('audio/tada.wav')} volume={0.6} /></Sequence>
        </>
      )}
    </AbsoluteFill>
  );
};
