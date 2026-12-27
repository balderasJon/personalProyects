import React from 'react';
import { AbsoluteFill, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { TextoAnimado } from '../TextoAnimado';
import { contraste, estiloPerfil, textoSecundario, fuenteLectura } from '../estilo';
import { FotoProducto } from '../FotoProducto';
import { resorte } from '../movimiento';
import { Marco, useArea, useCamara, useEntradaSalida, type PropsEscena } from './Marco';
import { medidaTexto } from '../medidas';

/** Detalle: una característica real del producto en un panel, con la foto en movimiento de cámara. */
export const ProductDetailScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const { escena, anuncio, fotoUrl, producto } = p;
  const colores = anuncio.identidad.colores;
  const perfil = anuncio.storyboard.perfil;
  const est = estiloPerfil(perfil, anuncio.identidad.tipografia);
  const estiloFoto = useEntradaSalida(p);
  const estiloPanel = useEntradaSalida(p, 10);
  const camara = useCamara(p);
  const altoPanel = escena.textoSecundario ? 380 : 280;
  const altoFoto = Math.min(a.alto - altoPanel - 60, a.alto * 0.62);
  const chip = spring({ frame: frame - 4, fps, config: resorte(perfil) });
  return (
    <Marco p={p} centroY={a.arriba + a.alto * 0.38}>
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', position: 'relative', ...estiloFoto }}>
          <div style={camara.foto}>
            {fotoUrl && <FotoProducto url={fotoUrl} anchoMax={a.ancho * 0.92} altoMax={altoFoto * 0.92} perfil={perfil} colores={colores}
              sombraFuerte={escena.efectos.includes('profundidad')} />}
          </div>
          {producto?.categoria && (
            <div style={{
              position: 'absolute', top: -22, left: -22, transform: `scale(${chip})`, transformOrigin: 'left center',
              background: colores.acento, color: contraste(colores.acento), ...fuenteLectura(anuncio.identidad.tipografia), fontSize: 36,
              padding: '6px 26px', borderRadius: 999, boxShadow: `0 8px 20px ${colores.fondo}88`,
            }}>{producto.categoria}</div>
          )}
        </div>
        <div style={{
          marginTop: 46, width: a.ancho, minHeight: altoPanel * 0.6, borderRadius: est.radio, background: `${colores.primario}e6`,
          borderLeft: `14px solid ${colores.acento}`, boxShadow: `0 24px 50px ${colores.fondo}99`, padding: '26px 30px',
          display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 12, ...estiloPanel,
        }}>
          <TextoAnimado tipografia={anuncio.identidad.tipografia} texto={escena.textoPrincipal} animacion={escena.animacionTexto} perfil={perfil} colores={colores}
            medida={medidaTexto('detalle')} inicio={12} enfasis={false} />
          {escena.textoSecundario && <div style={textoSecundario(colores, 50, anuncio.identidad.tipografia)}>{escena.textoSecundario}</div>}
        </div>
      </AbsoluteFill>
    </Marco>
  );
};
