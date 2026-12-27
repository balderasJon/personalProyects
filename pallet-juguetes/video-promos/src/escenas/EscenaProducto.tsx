import React from 'react';
import { AbsoluteFill, Img, interpolate, spring, useCurrentFrame, useVideoConfig } from 'remotion';
import { Destello, Explosion, Fondo } from '../componentes/Graficos';
import { EtiquetaPrecio } from '../componentes/EtiquetaPrecio';
import { COLORES, FUENTE_TEXTO, FUENTE_TITULO, sombraTexto, tamNombre } from '../tema';
import type { ProductoVideo } from '../tipos';

/**
 * Escena de un juguete: fotografía original (sin deformar: object-fit contain), nombre y precio de la BD.
 * Todo el contenido queda dentro de las zonas seguras del formato.
 */
export const EscenaProducto: React.FC<{
  producto: ProductoVideo; indice: number; etiqueta: string | null; marca: string; zonaSuperior: number; zonaInferior: number;
}> = ({ producto, indice, etiqueta, marca, zonaSuperior, zonaInferior }) => {
  const frame = useCurrentFrame();
  const { fps, width, height } = useVideoConfig();

  // Presupuesto vertical dentro de la zona segura.
  const alto = height - zonaSuperior - zonaInferior;
  const conAnterior = producto.precioAnterior !== null && producto.precioAnterior > producto.precio;
  const altoChip = 76, altoNombre = 170, altoPrecio = 190 + (conAnterior ? 58 : 0), huecos = 20 + 26 + 18;
  const foto = Math.max(520, Math.min(860, alto - altoChip - altoNombre - altoPrecio - huecos));

  const entrada = spring({ frame, fps, config: { damping: 11, stiffness: 120, mass: 0.8 } });
  const flota = Math.sin(frame / 14) * 8;
  const zoom = interpolate(frame, [0, 90], [1, 1.04], { extrapolateRight: 'clamp' });
  const nombre = spring({ frame: frame - 8, fps, config: { damping: 14 } });
  const chip = spring({ frame: frame - 2, fps, config: { damping: 12 } });
  const lado = indice % 2 === 0 ? 1 : -1;
  const textoChip = etiqueta ?? (marca || null);
  const fs = tamNombre(producto.nombre);

  return (
    <AbsoluteFill>
      <Fondo semilla={`p-${producto.id}`} />
      <AbsoluteFill style={{ top: zonaSuperior, bottom: zonaInferior, height: 'auto', alignItems: 'center', justifyContent: 'flex-start' }}>
        {/* Etiqueta superior: modalidad (OFERTA, ¡NUEVO!, categoría) o nombre comercial */}
        <div style={{ position: 'relative', zIndex: 3, height: altoChip, display: 'flex', alignItems: 'center', justifyContent: 'center', marginBottom: 20 }}>
          {textoChip && (
            <div style={{
              transform: `scale(${chip}) rotate(${-2 * lado}deg)`, background: COLORES.amarillo, color: COLORES.azul,
              fontFamily: FUENTE_TITULO, fontSize: textoChip.length > 22 ? 36 : 46, padding: '10px 34px 4px', borderRadius: 999,
              border: `5px solid ${COLORES.azulNoche}`, boxShadow: `0 8px 0 ${COLORES.naranja}`, maxWidth: width - 120,
              whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis', letterSpacing: 1,
            }}>{textoChip}</div>
          )}
        </div>

        {/* Fotografía original */}
        <div style={{ position: 'relative', width: foto, height: foto, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
          <Explosion tam={foto * 1.22} inicio={3} puntas={20} giro={0.3 * lado} color={COLORES.naranja} borde={COLORES.amarillo} style={{ opacity: 0.9 }} />
          <div style={{
            position: 'relative', width: foto, height: foto, borderRadius: 56, background: COLORES.blanco,
            border: `10px solid ${COLORES.amarillo}`, boxShadow: '0 24px 0 rgba(6,16,46,.5)',
            transform: `translateY(${flota}px) scale(${entrada}) rotate(${(1 - entrada) * -10 * lado}deg)`,
            display: 'flex', alignItems: 'center', justifyContent: 'center', overflow: 'hidden',
          }}>
            <Img src={producto.fotoUrl} style={{ width: '88%', height: '88%', objectFit: 'contain', transform: `scale(${zoom})` }} />
          </div>
          <Destello x={foto * 0.06} y={foto * 0.12} tam={90} inicio={12} />
          <Destello x={foto * 0.95} y={foto * 0.2} tam={70} inicio={18} color={COLORES.amarillo} />
          <Destello x={foto * 0.9} y={foto * 0.92} tam={80} inicio={24} />
        </div>

        {/* Nombre de la BD (hasta 3 renglones) */}
        <div style={{
          height: altoNombre, marginTop: 26, width: width - 120, display: 'flex', alignItems: 'center', justifyContent: 'center',
          opacity: nombre, transform: `translateY(${(1 - nombre) * 40}px)`,
        }}>
          <div style={{
            fontFamily: FUENTE_TEXTO, fontWeight: 800, fontSize: fs, lineHeight: 1.04, color: COLORES.blanco, textAlign: 'center',
            textShadow: sombraTexto(COLORES.azulNoche, 4), display: '-webkit-box', WebkitLineClamp: 3, WebkitBoxOrient: 'vertical', overflow: 'hidden',
          }}>{producto.nombre}</div>
        </div>

        {/* Precio de la BD */}
        <div style={{ marginTop: 18, height: altoPrecio, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
          <EtiquetaPrecio precio={producto.precio} precioAnterior={producto.precioAnterior} tipoPrecioAnterior={producto.tipoPrecioAnterior} inicio={16} />
        </div>
      </AbsoluteFill>
    </AbsoluteFill>
  );
};
