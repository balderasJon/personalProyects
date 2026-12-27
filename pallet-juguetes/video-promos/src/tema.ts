import '@fontsource/luckiest-guy/400.css';
import '@fontsource/baloo-2/800.css';

export const COLORES = {
  amarillo: '#FFD60A',
  naranja: '#FF8A1F',
  rojo: '#E63946',
  rojoOscuro: '#B5162A',
  azul: '#0B1D51',
  azulMedio: '#16307A',
  azulNoche: '#06102E',
  blanco: '#FFFFFF',
} as const;

export const FUENTE_TITULO = '"Luckiest Guy", "Arial Black", Impact, sans-serif';
export const FUENTE_TEXTO = '"Baloo 2", "Arial Black", "Segoe UI", sans-serif';

/** Contorno grueso para que el texto se lea sobre cualquier fondo. */
export const sombraTexto = (color: string = COLORES.azulNoche, g = 6) =>
  [`${g}px ${g}px 0 ${color}`, `-${g / 2}px -${g / 2}px 0 ${color}`, `${g / 2}px -${g / 2}px 0 ${color}`, `-${g / 2}px ${g / 2}px 0 ${color}`, `0 ${g * 2}px ${g * 3}px rgba(0,0,0,.35)`].join(', ');

const pesos = new Intl.NumberFormat('es-MX', { style: 'currency', currency: 'MXN', currencyDisplay: 'narrowSymbol', minimumFractionDigits: 0, maximumFractionDigits: 2 });
const pesosCentavos = new Intl.NumberFormat('es-MX', { style: 'currency', currency: 'MXN', currencyDisplay: 'narrowSymbol', minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** Precio en pesos mexicanos: «$1,199» o «$269.50». */
export const formatoPesos = (v: number) => (Number.isInteger(v) ? pesos : pesosCentavos).format(v);

/**
 * Parte un texto en renglones de ~maxCar caracteres (sin cortar palabras) y calcula un tamaño de letra
 * para que el renglón más largo quepa en el ancho dado.
 */
export const renglonesAjustados = (texto: string, ancho: number, maxCar: number, tamMax: number, proporcion = 0.62) => {
  const palabras = texto.trim().split(/\s+/);
  const renglones: string[] = [];
  let actual = '';
  for (const p of palabras) {
    if (actual && (actual + ' ' + p).length > maxCar) { renglones.push(actual); actual = p; }
    else actual = actual ? actual + ' ' + p : p;
  }
  if (actual) renglones.push(actual);
  return renglones.map((r) => ({ texto: r, tam: Math.min(tamMax, Math.floor(ancho / (Math.max(r.length, 1) * proporcion))) }));
};

/** Tamaño de letra para el nombre del juguete (hasta 3 renglones en 940 px). */
export const tamNombre = (nombre: string) => {
  const n = nombre.length;
  if (n <= 22) return 78;
  if (n <= 40) return 66;
  if (n <= 60) return 56;
  if (n <= 85) return 47;
  if (n <= 110) return 41;
  return 36;
};
