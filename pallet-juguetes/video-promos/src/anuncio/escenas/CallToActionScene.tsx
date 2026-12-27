import React from 'react';
import { AbsoluteFill, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { Icono } from '../../escenas/Cierre';
import { contraste, estiloPerfil, textoSecundario, fuenteLectura } from '../estilo';
import { resorte } from '../movimiento';
import { TextoAnimado } from '../TextoAnimado';
import { Marco, useArea, useEntradaSalida, type PropsEscena } from './Marco';
import { medidaTexto } from '../medidas';

/** Llamado a la acción: qué hacer ahora y por dónde (solo canales configurados en la identidad). */
export const CallToActionScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const { escena, anuncio } = p;
  const { colores, contacto } = anuncio.identidad;
  const perfil = anuncio.storyboard.perfil;
  const est = estiloPerfil(perfil, anuncio.identidad.tipografia);
  const estilo = useEntradaSalida(p);
  const cta = anuncio.storyboard.cta;
  const valor = cta.canal === 'whatsapp' ? contacto.whatsApp : cta.canal === 'telefono' ? contacto.telefono : '';
  const boton = spring({ frame: frame - 14, fps, config: resorte(perfil) });
  const pulso = 1 + 0.04 * Math.sin(Math.max(0, frame - 24) / 4);
  const centroBoton = a.arriba + a.alto * 0.66;
  const tinta = contraste(colores.acento);
  return (
    <Marco p={p} centroY={centroBoton} fondoFoto={false}>
      <AbsoluteFill style={{ alignItems: 'center', padding: '0 70px' }}>
        <div style={{ position: 'absolute', top: 0, height: a.alto * 0.55, left: 70, right: 70, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 20, ...estilo }}>
          <TextoAnimado tipografia={anuncio.identidad.tipografia} texto={escena.textoPrincipal} animacion={escena.animacionTexto} perfil={perfil} colores={colores} medida={medidaTexto('llamado')} />
          {escena.textoSecundario && <div style={textoSecundario(colores, 54, anuncio.identidad.tipografia)}>{escena.textoSecundario}</div>}
        </div>
        <div style={{ position: 'absolute', top: a.alto * 0.66, left: 0, right: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 22, transform: 'translateY(-50%)' }}>
          <div style={{
            transform: `scale(${boton * pulso})`, background: colores.acento, color: tinta, borderRadius: 999, padding: '22px 56px',
            fontFamily: est.fuenteTitulo, fontWeight: est.pesoTitulo, fontSize: 62, letterSpacing: est.espaciado, whiteSpace: 'nowrap',
            boxShadow: `0 16px 0 ${colores.fondo}88, 0 0 60px ${colores.acento}88`, display: 'flex', alignItems: 'center', gap: 20, maxWidth: a.ancho,
          }}>
            {(cta.canal === 'whatsapp' || cta.canal === 'telefono') && <Icono tipo={cta.canal} />}
            <span>{est.mayusculas ? cta.texto.toLocaleUpperCase('es-MX') : cta.texto}</span>
          </div>
          {valor && <div style={{ ...textoSecundario(colores, 56, anuncio.identidad.tipografia), opacity: boton, ...fuenteLectura(anuncio.identidad.tipografia) }}>{valor}</div>}
          {cta.textoSecundario && <div style={{ ...textoSecundario(colores, 46, anuncio.identidad.tipografia), opacity: boton }}>{cta.textoSecundario}</div>}
        </div>
      </AbsoluteFill>
    </Marco>
  );
};
