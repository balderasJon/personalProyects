import React from 'react';
import { AbsoluteFill, Img, interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { Icono } from '../../escenas/Cierre';
import { FUENTE_TEXTO } from '../../tema';
import { estiloPerfil, textoSecundario } from '../estilo';
import { resorte } from '../movimiento';
import { TextoAnimado } from '../TextoAnimado';
import { Marco, useArea, type PropsEscena } from './Marco';

/**
 * Cierre de marca: firma el anuncio con la identidad configurada (logo, nombre, contacto). Solo muestra lo que el usuario
 * configuró; si la identidad está vacía, cierra con el llamado a la acción.
 */
export const BrandOutroScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const { escena, anuncio } = p;
  const { colores, contacto, nombre, logoUrl } = anuncio.identidad;
  const perfil = anuncio.storyboard.perfil;
  const est = estiloPerfil(perfil);
  const config = resorte(perfil);
  const contactos = ([
    ['whatsapp', contacto.whatsApp], ['telefono', contacto.telefono], ['facebook', contacto.facebook], ['instagram', contacto.instagram], ['tiktok', contacto.tikTok],
  ] as const).filter(([, v]) => v && v.trim().length > 0);
  const titulo = escena.textoPrincipal || nombre || anuncio.storyboard.cta.texto;
  const logo = spring({ frame, fps, config });
  const panel = spring({ frame: frame - 14, fps, config });
  // Animación de cierre: la luz final se apaga en los últimos cuadros para terminar limpio (sin corte brusco).
  const apagado = interpolate(frame, [p.duracion - 10, p.duracion], [0, 0.35], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  return (
    <Marco p={p} centroY={a.arriba + a.alto * 0.35} fondoFoto={false}>
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 34, padding: '0 70px' }}>
        {logoUrl && <Img src={logoUrl} style={{ maxWidth: 420, maxHeight: 260, objectFit: 'contain', transform: `scale(${logo})`, filter: `drop-shadow(0 12px 24px ${colores.fondo}aa)` }} />}
        <TextoAnimado texto={titulo} animacion={escena.animacionTexto} perfil={perfil} colores={colores} ancho={a.ancho} tamMax={120} maxCar={14} inicio={4} />
        {escena.textoSecundario && <div style={textoSecundario(colores, 54)}>{escena.textoSecundario}</div>}
        {contactos.length > 0 && (
          <div style={{
            transform: `scale(${panel})`, background: `${colores.primario}ee`, border: `3px solid ${colores.acento}`, borderRadius: est.radio,
            padding: '24px 40px', display: 'flex', flexDirection: 'column', gap: 16, boxShadow: `0 20px 50px ${colores.fondo}aa`,
          }}>
            {contactos.map(([tipo, valor]) => (
              <div key={tipo} style={{ display: 'flex', alignItems: 'center', gap: 18, fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: 52, color: colores.texto }}>
                <Icono tipo={tipo} /><span>{valor}</span>
              </div>
            ))}
          </div>
        )}
      </AbsoluteFill>
      <AbsoluteFill style={{ background: '#000', opacity: apagado, top: -anuncio.zonaSuperior, bottom: -anuncio.zonaInferior, height: 'auto' }} />
    </Marco>
  );
};
