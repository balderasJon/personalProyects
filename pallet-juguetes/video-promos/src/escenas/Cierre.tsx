import React from 'react';
import { AbsoluteFill, Img, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { Destello, Explosion, Fondo, Rayos } from '../componentes/Graficos';
import { COLORES, FUENTE_TEXTO, FUENTE_TITULO, renglonesAjustados, sombraTexto } from '../tema';
import type { PropsVideo } from '../tipos';

export const Icono: React.FC<{ tipo: 'telefono' | 'whatsapp' | 'facebook' | 'instagram' | 'tiktok' }> = ({ tipo }) => {
  const fondo = { telefono: COLORES.naranja, whatsapp: '#25D366', facebook: '#1877F2', instagram: '#E1306C', tiktok: '#111111' }[tipo];
  return (
    <svg width={64} height={64} viewBox="0 0 64 64" style={{ flex: 'none' }}>
      <circle cx="32" cy="32" r="32" fill={fondo} />
      {tipo === 'telefono' && <path d="M24 16c2 0 3 1 4 4l2 5c0 2-1 3-3 4 2 4 5 7 9 9 1-2 2-3 4-3l5 2c3 1 4 2 4 4 0 4-3 7-7 7-14 0-25-11-25-25 0-4 3-7 7-7z" fill="#fff" />}
      {tipo === 'whatsapp' && <><path d="M32 13a19 19 0 0 0-16 29l-3 10 10-3A19 19 0 1 0 32 13z" fill="#fff" /><path d="M26 23c1 0 2 0 2 1l2 5-2 2c1 3 4 5 7 7l2-2 5 2c1 0 1 1 1 2 0 2-2 4-5 4-7 0-14-7-14-14 0-4 1-7 2-7z" fill="#25D366" /></>}
      {tipo === 'facebook' && <path d="M35 52V35h6l1-7h-7v-4c0-2 1-3 3-3h4v-6l-6-1c-6 0-9 3-9 9v5h-6v7h6v17z" fill="#fff" />}
      {tipo === 'instagram' && <><rect x="16" y="16" width="32" height="32" rx="10" fill="none" stroke="#fff" strokeWidth="4" /><circle cx="32" cy="32" r="8" fill="none" stroke="#fff" strokeWidth="4" /><circle cx="42" cy="22" r="2.5" fill="#fff" /></>}
      {tipo === 'tiktok' && <path d="M36 14h6c1 5 4 8 9 8v6c-3 0-6-1-9-3v13a11 11 0 1 1-11-11v6a5 5 0 1 0 5 5z" fill="#fff" />}
    </svg>
  );
};

/** Cierre (~3 s): llamado a la acción y datos de contacto configurables. */
export const Cierre: React.FC<{ props: PropsVideo }> = ({ props }) => {
  const frame = useCurrentFrame();
  const { fps, width } = useVideoConfig();
  const { textos, marca, zonaSuperior, zonaInferior } = props;
  const renglones = renglonesAjustados(textos.cierreTitulo.toUpperCase(), width - 140, 12, 150, 0.6);
  const contactos = ([
    ['telefono', marca.telefono], ['whatsapp', marca.whatsApp], ['facebook', marca.facebook], ['instagram', marca.instagram], ['tiktok', marca.tikTok],
  ] as const).filter(([, v]) => v && v.trim().length > 0);
  const panel = spring({ frame: frame - 22, fps, config: { damping: 13 } });

  return (
    <AbsoluteFill>
      <Fondo semilla="cierre" tono="rojo" />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
        <Explosion tam={1300} inicio={0} puntas={24} giro={-0.4} color={COLORES.azul} borde={COLORES.amarillo} style={{ opacity: 0.85 }} />
        <Rayos inicio={2} tam={1500} cantidad={20} />
      </AbsoluteFill>
      <AbsoluteFill style={{ top: zonaSuperior, bottom: zonaInferior, height: 'auto', alignItems: 'center', justifyContent: 'center', gap: 22, padding: '0 60px' }}>
        {marca.logoUrl && (
          <Img src={marca.logoUrl} style={{
            maxWidth: 300, maxHeight: 160, objectFit: 'contain', transform: `scale(${spring({ frame, fps, config: { damping: 12 } })})`,
            filter: 'drop-shadow(0 8px 0 rgba(6,16,46,.5))',
          }} />
        )}
        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
          {renglones.map((r, i) => {
            const s = spring({ frame: frame - 3 - i * 5, fps, config: { damping: 8, stiffness: 170, mass: 0.6 } });
            return (
              <div key={i} style={{
                fontFamily: FUENTE_TITULO, fontSize: r.tam, lineHeight: 1.02, color: i % 2 ? COLORES.blanco : COLORES.amarillo,
                textShadow: sombraTexto(COLORES.azulNoche, 8), transform: `scale(${s})`, whiteSpace: 'nowrap',
              }}>{r.texto}</div>
            );
          })}
        </div>
        {[textos.cierreLinea1, textos.cierreLinea2].filter(Boolean).map((t, i) => {
          const s = spring({ frame: frame - 12 - i * 5, fps, config: { damping: 14 } });
          return (
            <div key={i} style={{
              fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: 50, lineHeight: 1.1, color: COLORES.blanco, textAlign: 'center',
              textShadow: sombraTexto(COLORES.azulNoche, 4), opacity: s, transform: `translateY(${(1 - s) * 30}px)`,
            }}>{t}</div>
          );
        })}
        {(contactos.length > 0 || marca.nombre) && (
          <div style={{
            marginTop: 10, background: COLORES.blanco, borderRadius: 40, padding: '24px 40px', border: `6px solid ${COLORES.amarillo}`,
            boxShadow: '0 14px 0 rgba(6,16,46,.45)', transform: `scale(${panel})`, display: 'flex', flexDirection: 'column', gap: 14, alignItems: 'flex-start',
          }}>
            {marca.nombre && (
              <div style={{ fontFamily: FUENTE_TITULO, fontSize: 52, color: COLORES.rojo, alignSelf: 'center' }}>{marca.nombre}</div>
            )}
            {contactos.map(([tipo, valor]) => (
              <div key={tipo} style={{ display: 'flex', alignItems: 'center', gap: 18, fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: 44, color: COLORES.azul }}>
                <Icono tipo={tipo} />
                <span>{valor}</span>
              </div>
            ))}
          </div>
        )}
      </AbsoluteFill>
      <Destello x={150} y={zonaSuperior + 100} tam={100} inicio={6} />
      <Destello x={width - 150} y={zonaSuperior + 200} tam={80} inicio={12} color={COLORES.amarillo} />
    </AbsoluteFill>
  );
};
