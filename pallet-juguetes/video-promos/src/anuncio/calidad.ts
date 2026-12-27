/**
 * Fase 7 · Legibilidad de los textos principales, medida con el mismo cálculo con el que se dibujan (medidas.ts).
 * La usan el render (calculateMetadata de la composición «Anuncio» detiene un video ilegible) y el editor
 * (aviso inmediato antes de exportar). Los textos secundarios usan tamaños fijos de 46 px o más.
 */
import { medidaTexto, renglonesTexto, tituloCierre } from './medidas';
import type { PropsAnuncio } from './tipos';

/** Criterio del proyecto para 1080 px de ancho: menos de 48 px no se lee en un teléfono; menos de 60 px se lee con esfuerzo. */
export const TAM_MINIMO = 48;
export const TAM_RECOMENDADO = 60;
export const RENGLONES_MAXIMOS = 3;

export type ProblemaTexto = { ruta: string; nivel: 'error' | 'aviso'; mensaje: string };

export const revisarTextos = (p: PropsAnuncio): ProblemaTexto[] => {
  const problemas: ProblemaTexto[] = [];
  const { perfil } = p.storyboard;
  const { tipografia, estiloCierre, logoUrl } = p.identidad;
  p.storyboard.escenas.forEach((e, i) => {
    const texto = e.tipo === 'cierre_marca' ? tituloCierre(e, p) : e.textoPrincipal;
    if (!texto?.trim()) return;
    const producto = p.productos.find((x) => x.id === e.productoId);
    const conFoto = !!producto?.fotos.find((f) => f.id === e.fotoId);
    const medida = medidaTexto(e.tipo, { conFoto, estiloCierre, conLogo: !!logoUrl });
    const { renglones } = renglonesTexto(texto, perfil, tipografia, medida);
    const menor = renglones.reduce((m, r) => Math.min(m, r.tam), Infinity);
    const ruta = `escenas[${i}].textoPrincipal`;
    const largo = renglones.find((r) => r.tam === menor)?.texto ?? '';
    if (menor < TAM_MINIMO)
      problemas.push({ ruta, nivel: 'error', mensaje: `El texto quedaría de ${menor} px y no se leería en un teléfono («${largo}» es muy largo para un renglón). Usa palabras más cortas.` });
    else if (menor < TAM_RECOMENDADO)
      problemas.push({ ruta, nivel: 'aviso', mensaje: `El texto queda de ${menor} px: se lee con esfuerzo («${largo}»). Conviene una palabra más corta.` });
    if (renglones.length > RENGLONES_MAXIMOS)
      problemas.push({ ruta, nivel: 'aviso', mensaje: `El texto ocupa ${renglones.length} renglones: en video conviene un máximo de ${RENGLONES_MAXIMOS}.` });
  });
  return problemas;
};
