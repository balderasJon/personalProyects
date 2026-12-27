import React, { useEffect, useState } from 'react';
import { AbsoluteFill, Html5Audio, Sequence, continueRender, delayRender, interpolate, staticFile, useVideoConfig } from 'remotion';
import { TransitionSeries } from '@remotion/transitions';
import { descriptoresCarga, fuentesIdentidad } from './fuentes';
import { cuadrosTransicion, cuadrosTotales, type EscenaStoryboard, type SonidoId, type TipoEscenaId } from '../storyboard/tipos';
import { BrandOutroScene } from './escenas/BrandOutroScene';
import { CallToActionScene } from './escenas/CallToActionScene';
import { HookScene } from './escenas/HookScene';
import { CUADRO_REVELADO, PriceRevealScene } from './escenas/PriceRevealScene';
import { ProductDetailScene } from './escenas/ProductDetailScene';
import { ProductShowcaseScene } from './escenas/ProductShowcaseScene';
import type { PropsEscena } from './escenas/Marco';
import { presentacion, tiempo } from './transiciones';
import type { PropsAnuncio } from './tipos';

/** Tipo de escena del storyboard → componente (catálogo cerrado: no hay otra forma de dibujar algo). */
const ESCENAS: Record<TipoEscenaId, React.FC<PropsEscena>> = {
  hook: HookScene, exhibicion: ProductShowcaseScene, detalle: ProductDetailScene,
  precio: PriceRevealScene, llamado: CallToActionScene, cierre_marca: BrandOutroScene,
};

export const duracionAnuncio = (p: PropsAnuncio) => Math.max(1, cuadrosTotales(p.storyboard));

/** Cuadro (relativo al inicio de la escena) en que suena cada efecto, alineado con lo que ocurre en pantalla. */
const momentoSonido = (s: SonidoId, e: EscenaStoryboard, cuadros: number): number => {
  switch (s) {
    case 'whoosh': return -6;
    case 'impacto': return 2;
    case 'pop': return e.tipo === 'precio' ? CUADRO_REVELADO - 2 : 10;
    case 'destello': return 4;
    case 'tada': return 6;
    case 'clic': return 14;
    case 'subida': return e.tipo === 'precio' ? CUADRO_REVELADO - 24 : cuadros - 24;
    default: return 0;
  }
};

const VOLUMEN_SONIDO: Record<SonidoId, number> = { whoosh: 0.5, impacto: 0.8, pop: 0.7, destello: 0.6, tada: 0.6, clic: 0.6, subida: 0.5 };

/** Espera a que las fuentes de la tipografía elegida estén cargadas antes de dibujar (evita medir con una fuente de respaldo). */
const useFuentes = (tipografia: string) => {
  const [handle] = useState(() => delayRender('Cargando fuentes'));
  useEffect(() => {
    Promise.all(descriptoresCarga(fuentesIdentidad(tipografia)).map((d) => document.fonts.load(d)))
      .catch(() => undefined).finally(() => continueRender(handle));
  }, [handle, tipografia]);
};

/** Composición «Anuncio»: dibuja un storyboard validado, escena por escena, con transiciones, música y efectos sincronizados. */
export const AnuncioVideo: React.FC<PropsAnuncio> = (props) => {
  useFuentes(props.identidad.tipografia);
  const { fps, width, height, durationInFrames } = useVideoConfig();
  const { storyboard, productos, audio } = props;
  const escenas = storyboard.escenas;

  // Inicio de cada escena en la línea de tiempo (las transiciones se traslapan con la escena siguiente).
  const inicios: number[] = [];
  escenas.reduce((t, e, i) => { inicios.push(t); return t + Math.round(e.duracionSeg * fps) - (i < escenas.length - 1 ? cuadrosTransicion(e.transicion, fps) : 0); }, 0);

  const pista = storyboard.musica.pista;
  const musica = pista === 'ninguna' ? null : pista === 'propia' ? audio.musicaPropiaUrl : staticFile(`audio/musica-${pista}.wav`);

  return (
    <AbsoluteFill style={{ backgroundColor: props.identidad.colores.fondo }}>
      <TransitionSeries>
        {escenas.map((e, i) => {
          const cuadros = Math.round(e.duracionSeg * fps);
          const producto = productos.find((x) => x.id === e.productoId) ?? null;
          const fotoUrl = producto?.fotos.find((f) => f.id === e.fotoId)?.url ?? null;
          const Escena = ESCENAS[e.tipo];
          const pres = i < escenas.length - 1 ? presentacion(e.transicion, width, height) : null;
          const t = cuadrosTransicion(e.transicion, fps);
          return (
            <React.Fragment key={e.id}>
              <TransitionSeries.Sequence durationInFrames={cuadros} name={`${e.tipo} · ${e.id}`}>
                <Escena escena={e} producto={producto} fotoUrl={fotoUrl} anuncio={props} duracion={cuadros} />
              </TransitionSeries.Sequence>
              {pres && t > 0 && <TransitionSeries.Transition presentation={pres} timing={tiempo(e.transicion, t)} />}
            </React.Fragment>
          );
        })}
      </TransitionSeries>

      {musica && (
        <Html5Audio src={musica} loop
          volume={(f) => storyboard.musica.volumen * interpolate(f, [0, 10, durationInFrames - 30, durationInFrames], [0, 1, 1, 0], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' })} />
      )}
      {audio.efectos && escenas.flatMap((e, i) => e.sonidos.map((s) => {
        const desde = Math.max(0, inicios[i] + momentoSonido(s, e, Math.round(e.duracionSeg * fps)));
        return (
          <Sequence key={`${e.id}-${s}`} from={desde} durationInFrames={Math.round(1.7 * fps)} name={`sonido ${s}`}>
            <Html5Audio src={staticFile(`audio/${s}.wav`)} volume={VOLUMEN_SONIDO[s]} />
          </Sequence>
        );
      }))}
    </AbsoluteFill>
  );
};
