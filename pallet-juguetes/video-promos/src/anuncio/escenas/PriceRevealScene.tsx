import React from 'react';
import { AbsoluteFill, Easing, interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { formatoPesos } from '../../tema';
import { contraste, estiloPerfil, textoSecundario, fuenteLectura } from '../estilo';
import { FotoProducto } from '../FotoProducto';
import { resorte } from '../movimiento';
import { TextoAnimado } from '../TextoAnimado';
import { Marco, useArea, useCamara, useEntradaSalida, type PropsEscena } from './Marco';
import { medidaTexto } from '../medidas';

/** Cuadro en que el precio termina de revelarse (los sonidos «pop» se alinean a este momento). */
export const CUADRO_REVELADO = 22;

/**
 * Revelado de precio: el precio SIEMPRE es el de la BD (el storyboard no lo trae). Sube contando hasta el valor exacto
 * y, si la BD tiene precio de comparación, lo muestra tachado con su origen. No calcula porcentajes.
 */
export const PriceRevealScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const { escena, anuncio, fotoUrl, producto } = p;
  const colores = anuncio.identidad.colores;
  const perfil = anuncio.storyboard.perfil;
  const est = estiloPerfil(perfil, anuncio.identidad.tipografia);
  const estiloFoto = useEntradaSalida(p);
  const camara = useCamara(p);
  if (!producto) return null;

  const altoFoto = a.alto * 0.5;
  const centroPrecio = a.arriba + a.alto * 0.72;
  const k = interpolate(frame, [8, CUADRO_REVELADO], [0, 1], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp', easing: Easing.out(Easing.cubic) });
  const valor = k >= 1 ? producto.precio : Math.round(producto.precio * k);
  const pop = spring({ frame: frame - 6, fps, config: resorte(perfil) });
  const latido = 1 + 0.03 * Math.sin(Math.max(0, frame - CUADRO_REVELADO) / 5);
  const texto = formatoPesos(valor);
  const final = formatoPesos(producto.precio);
  const tam = final.length <= 6 ? 190 : final.length <= 8 ? 160 : 130;
  const comparacion = producto.precioAnterior !== null && producto.precioAnterior > producto.precio;
  const aparece = interpolate(frame, [CUADRO_REVELADO, CUADRO_REVELADO + 8], [0, 1], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  const tinta = contraste(colores.acento);

  return (
    <Marco p={p} centroY={centroPrecio}>
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 22 }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', marginBottom: 10, ...estiloFoto }}>
          <div style={camara.foto}>
            {fotoUrl && <FotoProducto url={fotoUrl} anchoMax={a.ancho * 0.8} altoMax={altoFoto * 0.92} perfil={perfil} colores={colores} />}
          </div>
        </div>
        <div style={{ ...textoSecundario(colores, 48, anuncio.identidad.tipografia), maxWidth: a.ancho, display: '-webkit-box', WebkitLineClamp: 2, WebkitBoxOrient: 'vertical', overflow: 'hidden' }}>
          {producto.nombre}
        </div>
        {escena.textoPrincipal && <TextoAnimado tipografia={anuncio.identidad.tipografia} texto={escena.textoPrincipal} animacion={escena.animacionTexto} perfil={perfil} colores={colores}
          medida={medidaTexto('precio')} inicio={2} enfasis={false} />}
        <div style={{
          transform: `scale(${pop * latido}) rotate(${perfil === 'explosivo' || perfil === 'divertido' ? -3 : 0}deg)`,
          background: perfil === 'premium' ? 'transparent' : `linear-gradient(180deg, ${colores.acento}, ${colores.acento}dd)`,
          border: perfil === 'premium' ? `3px solid ${colores.acento}` : `8px solid ${colores.texto}`, borderRadius: est.radio,
          padding: '6px 48px 0', display: 'flex', alignItems: 'baseline', gap: 16, boxShadow: `0 20px 40px ${colores.fondo}aa`,
        }}>
          <span style={{
            fontFamily: est.fuenteTitulo, fontWeight: est.pesoTitulo, fontSize: tam, lineHeight: 1.1, fontVariantNumeric: 'tabular-nums',
            color: perfil === 'premium' ? colores.acento : tinta, minWidth: tam * final.length * 0.5, textAlign: 'center',
          }}>{texto}</span>
          <span style={{ ...fuenteLectura(anuncio.identidad.tipografia), fontSize: 40, color: perfil === 'premium' ? colores.texto : tinta }}>MXN</span>
        </div>
        {comparacion && (
          <div style={{ ...textoSecundario(colores, 50, anuncio.identidad.tipografia), opacity: aparece, display: 'flex', gap: 16, alignItems: 'baseline' }}>
            <span>{producto.tipoPrecioAnterior === 'tiendas' ? 'En tiendas' : 'Antes'}</span>
            <span style={{ position: 'relative' }}>
              {formatoPesos(producto.precioAnterior!)}
              <span style={{ position: 'absolute', left: -6, right: -6, top: '50%', height: 6, background: colores.secundario, transform: 'rotate(-8deg)', borderRadius: 3 }} />
            </span>
          </div>
        )}
      </AbsoluteFill>
    </Marco>
  );
};
