import React from 'react';
import { AbsoluteFill } from 'remotion';
import { TextoAnimado } from '../TextoAnimado';
import { textoSecundario } from '../estilo';
import { FotoProducto } from '../FotoProducto';
import { Marco, useArea, useCamara, useEntradaSalida, type PropsEscena } from './Marco';
import { medidaTexto } from '../medidas';

/** Gancho inicial: frase corta y grande para detener el scroll; si trae foto, un adelanto del producto. */
export const HookScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const { escena, anuncio, fotoUrl } = p;
  const colores = anuncio.identidad.colores;
  const perfil = anuncio.storyboard.perfil;
  const estilo = useEntradaSalida(p);
  const estiloFoto = useEntradaSalida(p, 6);
  const camara = useCamara(p);
  const centroY = a.arriba + a.alto * (fotoUrl ? 0.32 : 0.45);
  return (
    <Marco p={p} centroY={centroY} fondoFoto={false}>
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 40, padding: '0 70px' }}>
        <div style={{ ...estilo, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 24 }}>
          <TextoAnimado tipografia={anuncio.identidad.tipografia} texto={escena.textoPrincipal} animacion={escena.animacionTexto} perfil={perfil} colores={colores}
            medida={medidaTexto('hook', { conFoto: !!fotoUrl })} />
          {escena.textoSecundario && <div style={textoSecundario(colores, 54, anuncio.identidad.tipografia)}>{escena.textoSecundario}</div>}
        </div>
        {fotoUrl && (
          <div style={estiloFoto}>
            <div style={camara.foto}>
              <FotoProducto url={fotoUrl} anchoMax={a.ancho * 0.72} altoMax={a.alto * 0.42} perfil={perfil} colores={colores} />
            </div>
          </div>
        )}
      </AbsoluteFill>
    </Marco>
  );
};
