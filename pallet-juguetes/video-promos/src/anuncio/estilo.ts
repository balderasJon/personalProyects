/** Estilo visual por perfil creativo, siempre con los colores de la identidad configurada. */
import type React from 'react';
import { FUENTE_TEXTO, FUENTE_TITULO, sombraTexto } from '../tema';
import type { PerfilId } from '../storyboard/tipos';
import type { ColoresIdentidad } from './tipos';

export type EstiloPerfil = {
  fuenteTitulo: string;
  pesoTitulo: number;
  mayusculas: boolean;
  espaciado: number;
  /** Proporción ancho/alto de un carácter de la fuente de título (para ajustar el tamaño al ancho). */
  proporcion: number;
  sombra: (c: ColoresIdentidad, grosor: number) => string;
  /** Radio de esquinas de paneles y fotos. */
  radio: number;
  /** Borde alrededor de la fotografía. */
  bordeFoto: (c: ColoresIdentidad) => string;
};

const suave = (c: ColoresIdentidad) => `0 6px 28px ${c.fondo}cc, 0 2px 4px ${c.fondo}`;

export const estiloPerfil = (perfil: PerfilId): EstiloPerfil => {
  switch (perfil) {
    case 'cinematico':
      return { fuenteTitulo: FUENTE_TEXTO, pesoTitulo: 800, mayusculas: true, espaciado: 6, proporcion: 0.68, sombra: suave, radio: 18, bordeFoto: () => 'none' };
    case 'premium':
      return { fuenteTitulo: FUENTE_TEXTO, pesoTitulo: 800, mayusculas: false, espaciado: 1, proporcion: 0.55, sombra: suave, radio: 28, bordeFoto: (c) => `2px solid ${c.acento}88` };
    case 'divertido':
      return { fuenteTitulo: FUENTE_TITULO, pesoTitulo: 400, mayusculas: true, espaciado: 1, proporcion: 0.6, sombra: (c, g) => sombraTexto(c.fondo, g), radio: 56, bordeFoto: (c) => `10px solid ${c.acento}` };
    case 'explosivo':
    default:
      return { fuenteTitulo: FUENTE_TITULO, pesoTitulo: 400, mayusculas: true, espaciado: 1, proporcion: 0.6, sombra: (c, g) => sombraTexto(c.fondo, g), radio: 40, bordeFoto: (c) => `8px solid ${c.texto}` };
  }
};

/** Estilo del texto secundario (siempre la fuente de lectura). */
export const textoSecundario = (c: ColoresIdentidad, tam = 46): React.CSSProperties => ({
  fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: tam, lineHeight: 1.12, color: c.texto, textAlign: 'center', textShadow: suave(c),
});

/** Color legible (negro o blanco) sobre un fondo dado. */
export const contraste = (hex: string) => {
  const h = hex.replace('#', '');
  const n = parseInt(h.length === 3 ? h.split('').map((x) => x + x).join('') : h.slice(0, 6), 16);
  const [r, g, b] = [(n >> 16) & 255, (n >> 8) & 255, n & 255];
  return 0.299 * r + 0.587 * g + 0.114 * b > 150 ? '#111111' : '#FFFFFF';
};
