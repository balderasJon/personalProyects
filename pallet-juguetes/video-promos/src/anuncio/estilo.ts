/** Estilo visual por perfil creativo, siempre con los colores de la identidad configurada. */
import type React from 'react';
import { sombraTexto } from '../tema';
import type { PerfilId, TipografiaId } from '../storyboard/tipos';
import { fuentesIdentidad } from './fuentes';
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

/** Margen sobre el ancho medido de la fuente, para que el texto nunca roce el borde (contorno, rebote, escala). */
const MARGEN_ANCHO = 1.2;

/**
 * El perfil decide el tratamiento (mayúsculas, espaciado, sombra, radios); la tipografía de la identidad decide las fuentes:
 * llamativa para los perfiles enérgicos (explosivo, divertido) y sobria para los tranquilos (cinemático, premium).
 */
export const estiloPerfil = (perfil: PerfilId, tipografia?: TipografiaId | string): EstiloPerfil => {
  const f = fuentesIdentidad(tipografia);
  const con = (fu: typeof f.llamativa, mayusculas: boolean) => ({
    fuenteTitulo: fu.familia, pesoTitulo: fu.peso, mayusculas, proporcion: (mayusculas ? fu.anchoMayus : fu.anchoMixto) * MARGEN_ANCHO,
  });
  switch (perfil) {
    case 'cinematico':
      return { ...con(f.sobria, true), espaciado: 6, sombra: suave, radio: 18, bordeFoto: () => 'none' };
    case 'premium':
      return { ...con(f.sobria, false), espaciado: 1, sombra: suave, radio: 28, bordeFoto: (c) => `2px solid ${c.acento}88` };
    case 'divertido':
      return { ...con(f.llamativa, true), espaciado: 1, sombra: (c, g) => sombraTexto(c.fondo, g), radio: 56, bordeFoto: (c) => `10px solid ${c.acento}` };
    case 'explosivo':
    default:
      return { ...con(f.llamativa, true), espaciado: 1, sombra: (c, g) => sombraTexto(c.fondo, g), radio: 40, bordeFoto: (c) => `8px solid ${c.texto}` };
  }
};

/** Fuente de lectura de la identidad (textos secundarios, contacto, etiquetas). */
export const fuenteLectura = (tipografia?: TipografiaId | string): React.CSSProperties => {
  const l = fuentesIdentidad(tipografia).lectura;
  return { fontFamily: l.familia, fontWeight: l.peso };
};

/** Estilo del texto secundario (siempre la fuente de lectura). */
export const textoSecundario = (c: ColoresIdentidad, tam = 46, tipografia?: TipografiaId | string): React.CSSProperties => ({
  ...fuenteLectura(tipografia), fontSize: tam, lineHeight: 1.12, color: c.texto, textAlign: 'center', textShadow: suave(c),
});

/** Color legible (negro o blanco) sobre un fondo dado. */
export const contraste = (hex: string) => {
  const h = hex.replace('#', '');
  const n = parseInt(h.length === 3 ? h.split('').map((x) => x + x).join('') : h.slice(0, 6), 16);
  const [r, g, b] = [(n >> 16) & 255, (n >> 8) & 255, n & 255];
  return 0.299 * r + 0.587 * g + 0.114 * b > 150 ? '#111111' : '#FFFFFF';
};
