/**
 * Fuentes de la identidad visual. Solo las del catálogo (CatalogoCreativo.Tipografias), incluidas como paquetes
 * @fontsource con licencia OFL; se empaquetan con el proyecto, así el render no depende de internet ni de las fuentes del equipo.
 */
import '@fontsource/luckiest-guy/400.css';
import '@fontsource/baloo-2/800.css';
import '@fontsource/bebas-neue/400.css';
import '@fontsource/montserrat/800.css';
import '@fontsource/fredoka/700.css';
import '@fontsource/playfair-display/800.css';
import { CATALOGO } from '../storyboard/catalogo';
import type { TipografiaId } from '../storyboard/tipos';

export type Fuente = {
  /** Pila CSS: la fuente del catálogo y respaldos genéricos. */
  familia: string;
  peso: number;
  /** Ancho promedio de carácter / tamaño, medido (mayúsculas y texto mixto). */
  anchoMayus: number;
  anchoMixto: number;
};

export type FuentesIdentidad = { llamativa: Fuente; sobria: Fuente; lectura: Fuente };

const RESPALDO = '"Arial Black", "Segoe UI", sans-serif';

const fuente = (f: { familia: string; peso: number; anchoMayus: number; anchoMixto: number }): Fuente => ({
  familia: `"${f.familia}", ${RESPALDO}`, peso: f.peso, anchoMayus: f.anchoMayus, anchoMixto: f.anchoMixto,
});

/** Fuentes de una tipografía del catálogo (si el id no existe, la original). */
export const fuentesIdentidad = (id: TipografiaId | string | undefined): FuentesIdentidad => {
  const t = CATALOGO.tipografias.find((x) => x.id === id) ?? CATALOGO.tipografias[0];
  return { llamativa: fuente(t.llamativa), sobria: fuente(t.sobria), lectura: fuente(t.lectura) };
};

/** Descriptores para document.fonts.load (esperar a que estén listas antes de dibujar). */
export const descriptoresCarga = (f: FuentesIdentidad) =>
  [f.llamativa, f.sobria, f.lectura].map((x) => `${x.peso} 100px ${x.familia.split(',')[0]}`);
