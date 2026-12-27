/**
 * Datos de la composición «Anuncio». Los arma el backend a partir de un storyboard ya validado:
 *   · storyboard: qué contar y cómo (solo ids del catálogo y textos cortos validados);
 *   · productos: datos reales de la BD (nombre, precio, fotos originales con URL temporal);
 *   · identidad: identidad visual configurable (nombre, logo, colores, tipografía, cierre, contacto). Nada de marca va fijo en el código.
 */
import type { EstiloCierreId, StoryboardAnuncio, TipografiaId } from '../storyboard/tipos';

export type FotoAnuncio = { id: string; url: string };

export type ProductoAnuncio = {
  id: string;
  nombre: string;
  categoria: string;
  /** Precio anunciado en MXN (de la BD). */
  precio: number;
  /** Precio de comparación real de la BD, si existe. */
  precioAnterior: number | null;
  tipoPrecioAnterior: 'anterior' | 'tiendas' | null;
  fotos: FotoAnuncio[];
};

export type ColoresIdentidad = {
  /** Fondo profundo de las escenas. */
  fondo: string;
  /** Color principal de la marca (paneles, botones). */
  primario: string;
  /** Color de apoyo (degradados, bordes). */
  secundario: string;
  /** Color de énfasis (precio, palabras destacadas, destellos). */
  acento: string;
  /** Color del texto sobre el fondo. */
  texto: string;
};

export type IdentidadVisual = {
  /** Nombre comercial; vacío si el usuario no lo configuró. */
  nombre: string;
  logoUrl: string | null;
  colores: ColoresIdentidad;
  /** Combinación de fuentes del catálogo. */
  tipografia: TipografiaId;
  /** Diseño de la escena de cierre de marca. */
  estiloCierre: EstiloCierreId;
  /** Logo pequeño en una esquina de las escenas intermedias (requiere logoUrl). */
  logoEnEscenas: boolean;
  contacto: { telefono: string; whatsApp: string; facebook: string; instagram: string; tikTok: string };
};

export type PropsAnuncio = {
  formato: string;
  zonaSuperior: number;
  zonaInferior: number;
  storyboard: StoryboardAnuncio;
  productos: ProductoAnuncio[];
  identidad: IdentidadVisual;
  audio: { musicaPropiaUrl: string | null; efectos: boolean };
};

/** Colores neutros cuando la identidad no define los suyos (no son de ninguna marca). */
export const COLORES_PREDETERMINADOS: ColoresIdentidad = {
  fondo: '#06102E', primario: '#16307A', secundario: '#E63946', acento: '#FFD60A', texto: '#FFFFFF',
};
