/**
 * Medidas del texto principal de cada escena. Es la ÚNICA fuente de estas medidas: las escenas las usan para dibujar
 * y la revisión de calidad (calidad.ts) para comprobar que el texto se lea, así lo revisado es exactamente lo dibujado.
 */
import { ANCHO } from '../tipos';
import { renglonesAjustados } from '../tema';
import type { PerfilId } from '../storyboard/tipos';
import { estiloPerfil } from './estilo';
import type { EscenaStoryboard } from '../storyboard/tipos';
import type { PropsAnuncio } from './tipos';

/** Ancho útil (el mismo que useArea: 70 px de margen por lado). */
export const ANCHO_UTIL = ANCHO - 140;

export type MedidaTexto = { ancho: number; tamMax: number; maxCar: number };

/** Medidas del texto principal según el tipo de escena (y, en el cierre, el estilo y si hay logo). */
export const medidaTexto = (tipo: string, o: { conFoto?: boolean; estiloCierre?: string; conLogo?: boolean } = {}): MedidaTexto => {
  switch (tipo) {
    case 'hook': return { ancho: ANCHO_UTIL * 0.88, tamMax: o.conFoto ? 130 : 160, maxCar: 12 };
    case 'exhibicion': return { ancho: ANCHO_UTIL, tamMax: 100, maxCar: 18 };
    case 'detalle': return { ancho: ANCHO_UTIL - 100, tamMax: 96, maxCar: 18 };
    case 'precio': return { ancho: ANCHO_UTIL, tamMax: 84, maxCar: 20 };
    case 'llamado': return { ancho: ANCHO_UTIL, tamMax: 140, maxCar: 12 };
    case 'cierre_marca':
      if (o.estiloCierre === 'tarjeta') return { ancho: ANCHO_UTIL, tamMax: 110, maxCar: 14 };
      if (o.estiloCierre === 'minimalista') return { ancho: ANCHO_UTIL - 40, tamMax: o.conLogo ? 90 : 120, maxCar: 16 };
      return { ancho: ANCHO_UTIL, tamMax: 120, maxCar: 14 };
    default: return { ancho: ANCHO_UTIL, tamMax: 100, maxCar: 18 };
  }
};

/** Renglones y tamaño de letra con que se dibuja un texto principal (mismo cálculo que TextoAnimado). */
export const renglonesTexto = (texto: string, perfil: PerfilId, tipografia: string | undefined, m: MedidaTexto) => {
  const est = estiloPerfil(perfil, tipografia);
  const t = est.mayusculas ? texto.toLocaleUpperCase('es-MX') : texto;
  return { texto: t, renglones: renglonesAjustados(t, m.ancho, m.maxCar, m.tamMax, est.proporcion + est.espaciado / 100) };
};

/** Texto grande del cierre: el de la escena, o el nombre comercial, o el del llamado. */
export const tituloCierre = (escena: EscenaStoryboard, anuncio: PropsAnuncio) =>
  escena.textoPrincipal || anuncio.identidad.nombre || anuncio.storyboard.cta.texto;
