import React from 'react';
import { AbsoluteFill } from 'remotion';
import { TextoAnimado } from '../TextoAnimado';
import { textoSecundario } from '../estilo';
import { FotoProducto } from '../FotoProducto';
import { Marco, useArea, useCamara, useEntradaSalida, type PropsEscena } from './Marco';
import { medidaTexto } from '../medidas';

/** Exhibición: la fotografía original como protagonista, con el texto principal debajo. */
export const ProductShowcaseScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const { escena, anuncio, fotoUrl } = p;
  const colores = anuncio.identidad.colores;
  const perfil = anuncio.storyboard.perfil;
  const estiloFoto = useEntradaSalida(p);
  const estiloTexto = useEntradaSalida(p, 8);
  const camara = useCamara(p);
  const altoTexto = escena.textoSecundario ? 340 : 240;
  const altoFoto = a.alto - altoTexto - 50;
  const centroY = a.arriba + a.alto * 0.4;
  const sombraFuerte = escena.efectos.includes('profundidad');
  return (
    <Marco p={p} centroY={centroY}>
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', ...estiloFoto }}>
          <div style={camara.foto}>
            {fotoUrl && <FotoProducto url={fotoUrl} anchoMax={a.ancho} altoMax={altoFoto * 0.94} perfil={perfil} colores={colores} sombraFuerte={sombraFuerte} />}
          </div>
        </div>
        <div style={{ minHeight: altoTexto * 0.6, marginTop: 40, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 14, ...estiloTexto }}>
          {escena.textoPrincipal && <TextoAnimado tipografia={anuncio.identidad.tipografia} texto={escena.textoPrincipal} animacion={escena.animacionTexto} perfil={perfil} colores={colores}
            medida={medidaTexto('exhibicion')} inicio={6} />}
          {escena.textoSecundario && <div style={{ ...textoSecundario(colores, 50, anuncio.identidad.tipografia), maxWidth: a.ancho }}>{escena.textoSecundario}</div>}
        </div>
      </AbsoluteFill>
    </Marco>
  );
};
