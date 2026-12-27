import React from 'react';
import { Composition, type CalculateMetadataFunction } from 'remotion';
import { PromoCarrusel, duracionTotal } from './PromoCarrusel';
import { ALTO, ANCHO, FORMATOS, FPS, type PropsVideo } from './tipos';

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
  </>
);
