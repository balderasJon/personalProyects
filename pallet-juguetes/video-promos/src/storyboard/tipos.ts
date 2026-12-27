/**
 * Storyboard de anuncio (versión 1): contrato entre el motor creativo, el editor, la vista previa y el render.
 * Espejo de Servicios/Videos/Storyboard/ModeloStoryboard.cs. Los identificadores salen del catálogo generado (catalogo.ts),
 * así TypeScript rechaza en compilación cualquier id que no exista.
 * El storyboard nunca trae precios, URLs ni estilos: el backend agrega los datos reales del producto y la identidad visual.
 */
import { CATALOGO } from './catalogo';

type IdDe<T extends readonly { id: string }[]> = T[number]['id'];

export type TipoAnuncioId = IdDe<typeof CATALOGO.tiposAnuncio>;
export type TipoEscenaId = IdDe<typeof CATALOGO.tiposEscena>;
export type EntradaId = IdDe<typeof CATALOGO.entradas>;
export type SalidaId = IdDe<typeof CATALOGO.salidas>;
export type CamaraId = IdDe<typeof CATALOGO.camaras>;
export type TransicionId = IdDe<typeof CATALOGO.transiciones>;
export type EfectoId = IdDe<typeof CATALOGO.efectos>;
export type AnimacionTextoId = IdDe<typeof CATALOGO.animacionesTexto>;
export type PistaId = IdDe<typeof CATALOGO.musica>;
export type SonidoId = IdDe<typeof CATALOGO.sonidos>;
export type CanalCtaId = IdDe<typeof CATALOGO.canalesCta>;
export type PerfilId = IdDe<typeof CATALOGO.perfiles>;
export type TipografiaId = IdDe<typeof CATALOGO.tipografias>;
export type PaletaId = IdDe<typeof CATALOGO.paletas>;
export type EstiloCierreId = IdDe<typeof CATALOGO.estilosCierre>;

export type EscenaStoryboard = {
  id: string;
  tipo: TipoEscenaId;
  duracionSeg: number;
  productoId: string | null;
  fotoId: string | null;
  textoPrincipal: string;
  textoSecundario: string;
  animacionTexto: AnimacionTextoId;
  entrada: EntradaId;
  salida: SalidaId;
  camara: CamaraId;
  transicion: TransicionId;
  efectos: EfectoId[];
  sonidos: SonidoId[];
};

/** Storyboard ya validado y normalizado por el backend (ValidadorStoryboard). */
export type StoryboardAnuncio = {
  version: 1;
  tipoAnuncio: TipoAnuncioId;
  perfil: PerfilId;
  titulo: string;
  duracionSeg: number;
  musica: { pista: PistaId; volumen: number };
  escenas: EscenaStoryboard[];
  cta: { texto: string; textoSecundario: string; canal: CanalCtaId };
};

/** Duración de una transición en cuadros (0 para «corte»). */
export const cuadrosTransicion = (id: TransicionId, fps: number = CATALOGO.fps): number =>
  Math.round((CATALOGO.transiciones.find((t) => t.id === id)?.duracionSeg ?? 0) * fps);

/** Duración total en cuadros: suma de escenas menos los traslapes de las transiciones (misma regla que el validador). */
export const cuadrosTotales = (s: StoryboardAnuncio, fps: number = CATALOGO.fps): number =>
  s.escenas.reduce((total, e, i) => total + Math.round(e.duracionSeg * fps) - (i < s.escenas.length - 1 ? cuadrosTransicion(e.transicion, fps) : 0), 0);
