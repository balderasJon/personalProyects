import React from 'react';
import { Composition, type CalculateMetadataFunction } from 'remotion';
import { PromoCarrusel, duracionTotal } from './PromoCarrusel';
import { ALTO, ANCHO, FORMATOS, FPS, type PropsVideo } from './tipos';
import { AnuncioVideo, duracionAnuncio } from './anuncio/AnuncioVideo';
import { revisarTextos } from './anuncio/calidad';
import { COLORES_PREDETERMINADOS, type PropsAnuncio } from './anuncio/tipos';

/**
 * Props de ejemplo solo para Remotion Studio: sin juguetes (los datos reales nunca se copian a este proyecto;
 * los manda el backend en cada render). La vista previa con productos se genera desde la aplicación › Videos.
 */
const ejemplo = (zonaSuperior: number, zonaInferior: number, formato: string): PropsVideo => ({
  formato, zonaSuperior, zonaInferior, modalidad: 'general', etiqueta: null,
  marca: { nombre: '', telefono: '', whatsApp: '', facebook: '', instagram: '', tikTok: '', logoUrl: null },
  textos: {
    intro: '¡DESCUBRE NUESTRAS PROMOCIONES!', cierreTitulo: '¡ENCUENTRA TU FAVORITO!',
    cierreLinea1: 'Consulta disponibilidad y precios.', cierreLinea2: '¡Envíanos un mensaje y haz tu pedido!',
  },
  audio: { musica: true, musicaUrl: null, volumenMusica: 0.35, efectos: true },
  segundosPorProducto: 3,
  productos: [],
});

const metadatos: CalculateMetadataFunction<PropsVideo> = ({ props }) => ({ durationInFrames: duracionTotal(props) });

/**
 * Ejemplo para Remotion Studio de la composición «Anuncio» (storyboard sin productos ni identidad: solo muestra la estructura).
 * Los anuncios reales llegan del backend con un storyboard validado, productos de la BD y la identidad configurada.
 */
const ejemploAnuncio: PropsAnuncio = {
  formato: 'instagram_reels', zonaSuperior: 220, zonaInferior: 420,
  storyboard: {
    version: 1, tipoAnuncio: 'producto_individual', perfil: 'explosivo', titulo: 'Ejemplo', duracionSeg: 5.6,
    musica: { pista: 'energica', volumen: 0.4 },
    escenas: [
      { id: 'h', tipo: 'hook', duracionSeg: 2, productoId: null, fotoId: null, textoPrincipal: 'Texto del gancho', textoSecundario: '', animacionTexto: 'rebote',
        entrada: 'escala_rebote', salida: 'ninguna', camara: 'estatica', transicion: 'destello', efectos: ['rayos', 'destellos'], sonidos: ['impacto'] },
      { id: 'l', tipo: 'llamado', duracionSeg: 2, productoId: null, fotoId: null, textoPrincipal: 'Llamado a la acción', textoSecundario: '', animacionTexto: 'palabra_a_palabra',
        entrada: 'deslizar_arriba', salida: 'ninguna', camara: 'estatica', transicion: 'fundido', efectos: ['anillo_pulso'], sonidos: ['clic'] },
      { id: 'c', tipo: 'cierre_marca', duracionSeg: 2, productoId: null, fotoId: null, textoPrincipal: '', textoSecundario: '', animacionTexto: 'mascara',
        entrada: 'aparecer', salida: 'ninguna', camara: 'estatica', transicion: 'corte', efectos: ['particulas'], sonidos: ['tada'] },
    ],
    cta: { texto: 'Envíanos un mensaje', textoSecundario: '', canal: 'mensaje_directo' },
  },
  productos: [],
  identidad: { nombre: '', logoUrl: null, colores: COLORES_PREDETERMINADOS, tipografia: 'jugueton', estiloCierre: 'logo_contactos', logoEnEscenas: false, contacto: { telefono: '', whatsApp: '', facebook: '', instagram: '', tikTok: '' } },
  audio: { musicaPropiaUrl: null, efectos: true },
};

/** Antes de renderizar se revisa la legibilidad (Fase 7): un texto que no se leería detiene el render con el motivo. */
const metadatosAnuncio: CalculateMetadataFunction<PropsAnuncio> = ({ props }) => {
  const errores = revisarTextos(props).filter((x) => x.nivel === 'error');
  if (errores.length > 0) throw new Error('Calidad: ' + errores.map((x) => x.mensaje).join(' '));
  return { durationInFrames: duracionAnuncio(props) };
};

export const Root: React.FC = () => (
  <>
    {FORMATOS.map((f) => (
      <Composition
        key={f.id}
        id={f.composicion}
        component={PromoCarrusel}
        width={ANCHO}
        height={ALTO}
        fps={FPS}
        durationInFrames={duracionTotal(ejemplo(f.zonaSuperior, f.zonaInferior, f.id))}
        defaultProps={ejemplo(f.zonaSuperior, f.zonaInferior, f.id)}
        calculateMetadata={metadatos}
      />
    ))}
    <Composition
      id="Anuncio"
      component={AnuncioVideo}
      width={ANCHO}
      height={ALTO}
      fps={FPS}
      durationInFrames={duracionAnuncio(ejemploAnuncio)}
      defaultProps={ejemploAnuncio}
      calculateMetadata={metadatosAnuncio}
    />
  </>
);
