import React from 'react';
import { AbsoluteFill, Img, interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { Icono } from '../../escenas/Cierre';
import { estiloPerfil, fuenteLectura, textoSecundario } from '../estilo';
import { resorte } from '../movimiento';
import { TextoAnimado } from '../TextoAnimado';
import type { ColoresIdentidad } from '../tipos';
import { Marco, useArea, type PropsEscena } from './Marco';
import { medidaTexto, tituloCierre } from '../medidas';

type Contacto = readonly [tipo: 'whatsapp' | 'telefono' | 'facebook' | 'instagram' | 'tiktok', valor: string];

const FilaContacto: React.FC<{ c: Contacto; colores: ColoresIdentidad; tipografia: string; tam: number; color?: string }> = ({ c, colores, tipografia, tam, color }) => (
  <div style={{ display: 'flex', alignItems: 'center', gap: 18, ...fuenteLectura(tipografia), fontSize: tam, color: color ?? colores.texto }}>
    <Icono tipo={c[0]} /><span>{c[1]}</span>
  </div>
);

/**
 * Cierre de marca: firma el anuncio con la identidad configurada (logo, nombre, contacto) en uno de los estilos del catálogo:
 *   · logo_contactos: logo, título y panel con los contactos;
 *   · tarjeta: todo dentro de una tarjeta del color principal;
 *   · minimalista: logo y nombre con mucho aire, solo el contacto principal.
 * Solo muestra lo que el usuario configuró; si la identidad está vacía, cierra con el llamado a la acción.
 */
export const BrandOutroScene: React.FC<PropsEscena> = (p) => {
  const a = useArea(p.anuncio);
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const { escena, anuncio } = p;
  const { colores, contacto, nombre, logoUrl, tipografia, estiloCierre } = anuncio.identidad;
  const perfil = anuncio.storyboard.perfil;
  const est = estiloPerfil(perfil, tipografia);
  const config = resorte(perfil);
  const contactos = ([
    ['whatsapp', contacto.whatsApp], ['telefono', contacto.telefono], ['facebook', contacto.facebook], ['instagram', contacto.instagram], ['tiktok', contacto.tikTok],
  ] as const).filter(([, v]) => v && v.trim().length > 0);
  const titulo = tituloCierre(escena, anuncio);
  const logo = spring({ frame, fps, config });
  const panel = spring({ frame: frame - 14, fps, config });
  // Animación de cierre: la luz final se apaga en los últimos cuadros para terminar limpio (sin corte brusco).
  const apagado = interpolate(frame, [p.duracion - 10, p.duracion], [0, 0.35], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  const sombraLogo = `drop-shadow(0 12px 24px ${colores.fondo}aa)`;
  const secundario = escena.textoSecundario && <div style={textoSecundario(colores, 54, tipografia)}>{escena.textoSecundario}</div>;

  let contenido: React.ReactNode;
  if (estiloCierre === 'tarjeta') {
    contenido = (
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 40, padding: '0 70px' }}>
        <TextoAnimado tipografia={tipografia} texto={titulo} animacion={escena.animacionTexto} perfil={perfil} colores={colores} medida={medidaTexto('cierre_marca', { estiloCierre: 'tarjeta' })} inicio={4} />
        {secundario}
        <div style={{
          transform: `scale(${panel})`, background: colores.primario, border: `4px solid ${colores.acento}`, borderRadius: Math.max(24, est.radio),
          padding: '44px 56px', width: a.ancho * 0.9, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 22,
          boxShadow: `0 24px 60px ${colores.fondo}cc`,
        }}>
          {logoUrl && <Img src={logoUrl} style={{ maxWidth: 320, maxHeight: 190, objectFit: 'contain', transform: `scale(${logo})` }} />}
          {nombre && nombre !== titulo && <div style={{ fontFamily: est.fuenteTitulo, fontWeight: est.pesoTitulo, fontSize: 64, color: colores.texto, textAlign: 'center', lineHeight: 1.05 }}>{nombre}</div>}
          {contactos.length > 0 && <div style={{ height: 4, width: '60%', background: `${colores.acento}aa`, borderRadius: 2 }} />}
          {contactos.map((c) => <FilaContacto key={c[0]} c={c} colores={colores} tipografia={tipografia} tam={48} />)}
        </div>
      </AbsoluteFill>
    );
  } else if (estiloCierre === 'minimalista') {
    const principal = contactos[0];
    const aparece = interpolate(frame, [18, 34], [0, 1], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
    const respiro = interpolate(frame, [0, p.duracion], [0.96, 1.02]);
    contenido = (
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 46, padding: '0 90px' }}>
        {logoUrl && <Img src={logoUrl} style={{ maxWidth: 540, maxHeight: 340, objectFit: 'contain', opacity: logo, transform: `scale(${respiro})`, filter: sombraLogo }} />}
        {nombre && nombre !== titulo && (
          <div style={{ ...fuenteLectura(tipografia), fontSize: 40, letterSpacing: 6, color: colores.acento, textAlign: 'center', opacity: logo }}>
            {nombre.toLocaleUpperCase('es-MX')}
          </div>
        )}
        <TextoAnimado tipografia={tipografia} texto={titulo} animacion={escena.animacionTexto} perfil={perfil} colores={colores} medida={medidaTexto('cierre_marca', { estiloCierre: 'minimalista', conLogo: !!logoUrl })} inicio={8} enfasis={false} />
        {secundario}
        {principal && (
          <div style={{ opacity: aparece, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 18 }}>
            <div style={{ height: 3, width: 160, background: colores.acento, borderRadius: 2 }} />
            <FilaContacto c={principal} colores={colores} tipografia={tipografia} tam={46} />
          </div>
        )}
      </AbsoluteFill>
    );
  } else {
    contenido = (
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 34, padding: '0 70px' }}>
        {logoUrl && <Img src={logoUrl} style={{ maxWidth: 420, maxHeight: 260, objectFit: 'contain', transform: `scale(${logo})`, filter: sombraLogo }} />}
        <TextoAnimado tipografia={tipografia} texto={titulo} animacion={escena.animacionTexto} perfil={perfil} colores={colores} medida={medidaTexto('cierre_marca', { estiloCierre: 'logo_contactos' })} inicio={4} />
        {secundario}
        {contactos.length > 0 && (
          <div style={{
            transform: `scale(${panel})`, background: `${colores.primario}ee`, border: `3px solid ${colores.acento}`, borderRadius: est.radio,
            padding: '24px 40px', display: 'flex', flexDirection: 'column', gap: 16, boxShadow: `0 20px 50px ${colores.fondo}aa`,
          }}>
            {contactos.map((c) => <FilaContacto key={c[0]} c={c} colores={colores} tipografia={tipografia} tam={52} />)}
          </div>
        )}
      </AbsoluteFill>
    );
  }

  return (
    <Marco p={p} centroY={a.arriba + a.alto * 0.35} fondoFoto={false}>
      {contenido}
      <AbsoluteFill style={{ background: '#000', opacity: apagado, top: -anuncio.zonaSuperior, bottom: -anuncio.zonaInferior, height: 'auto' }} />
    </Marco>
  );
};
