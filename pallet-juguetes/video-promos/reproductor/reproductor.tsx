/**
 * Reproductor del editor de anuncios (Fase 6). Se empaqueta con esbuild (scripts/construir-reproductor.mjs) en
 * dist/reproductor/ y la aplicación web lo carga bajo demanda. Usa la MISMA composición «Anuncio» que el render final,
 * así la vista previa coincide con el MP4 sin renderizar nada: cada edición solo cambia las props.
 *
 * API global (la usa wwwroot/js/videos.js):
 *   const r = window.PCReproductor.montar(elemento, props, { staticBase });
 *   r.actualizar(props); r.irA(segundos); r.segundoActual(); r.destruir();
 *   window.PCReproductor.revisarTextos(props)  → legibilidad (misma regla que el render)
 */
import { Player, type PlayerRef } from '@remotion/player';
import React from 'react';
import { createRoot } from 'react-dom/client';
import { AnuncioVideo, duracionAnuncio } from '../src/anuncio/AnuncioVideo';
import type { PropsAnuncio } from '../src/anuncio/tipos';
import { CATALOGO } from '../src/storyboard/catalogo';
import { revisarTextos } from '../src/anuncio/calidad';

const FPS = CATALOGO.fps;

type Opciones = {
  /** Ruta desde la que se sirven los archivos de public/ (audio). */
  staticBase: string;
};

const montar = (elemento: HTMLElement, inicial: PropsAnuncio, opciones: Opciones) => {
  (window as unknown as { remotion_staticBase: string }).remotion_staticBase = opciones.staticBase.replace(/\/$/, '');
  const raiz = createRoot(elemento);
  const ref = React.createRef<PlayerRef>();
  let props = inicial;
  const pintar = () =>
    raiz.render(
      <Player
        ref={ref}
        component={AnuncioVideo}
        inputProps={props}
        durationInFrames={duracionAnuncio(props)}
        fps={FPS}
        compositionWidth={1080}
        compositionHeight={1920}
        controls
        loop
        clickToPlay
        doubleClickToFullscreen
        allowFullscreen
        style={{ width: '100%', aspectRatio: '9 / 16', borderRadius: 12, overflow: 'hidden', background: '#000' }}
      />,
    );
  pintar();
  return {
    /** Cambia el storyboard, la identidad o los productos sin recargar: conserva la posición si sigue dentro del video. */
    actualizar(nuevas: PropsAnuncio) {
      const cuadro = ref.current?.getCurrentFrame() ?? 0;
      props = nuevas;
      pintar();
      const total = duracionAnuncio(nuevas);
      if (cuadro >= total) setTimeout(() => ref.current?.seekTo(0));
    },
    /** Lleva la reproducción a un segundo (p. ej. al inicio de la escena que se está editando). */
    irA(segundos: number) {
      ref.current?.seekTo(Math.max(0, Math.min(duracionAnuncio(props) - 1, Math.round(segundos * FPS))));
    },
    segundoActual: () => (ref.current?.getCurrentFrame() ?? 0) / FPS,
    duracionSeg: () => duracionAnuncio(props) / FPS,
    destruir() {
      raiz.unmount();
    },
  };
};

(window as unknown as { PCReproductor: unknown }).PCReproductor = { montar, revisarTextos, version: 2 };
