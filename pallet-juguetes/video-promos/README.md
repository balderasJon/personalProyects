# Generador de videos promocionales (Remotion)

Carrusel animado vertical (1080 × 1920, 9:16, MP4 H.264, 30 FPS) con la **foto original, el nombre y el precio** de cada juguete,
tomados de la base de datos de *Control Pallet de Juguetes* en el momento de generar el video.

Se usa desde la aplicación: **Videos promocionales** (barra lateral).

## Instalación (una vez)

1. Node.js LTS: `winget install OpenJS.NodeJS.LTS` (o https://nodejs.org).
2. En esta carpeta:

```powershell
npm install
npx remotion browser ensure
```

`npm install` también genera la música y los efectos incluidos (`public/audio`) y construye el reproductor del editor de
anuncios (`dist/reproductor`, ~1.3 MB). `remotion browser ensure` descarga el Chrome Headless Shell que usa el renderizado
(~130 MB).

3. Reinicia la aplicación. En **Videos promocionales** ya no debe aparecer el aviso «Falta preparar el generador».

Si la carpeta no está en `pallet-juguetes/video-promos`, indícala en `src/PalletControl/appsettings.json`:
`"Videos": { "Proyecto": "D:/ruta/video-promos", "Node": "C:/Program Files/nodejs/node.exe" }`.

## Arquitectura

```
Navegador (wwwroot/js/videos.js)          ← solo ve datos ya validados; nunca la BD
   │  /api/videos/*  (con sesión)
ASP.NET Core (backend existente)
   ├─ CatalogoVideo      consulta productos, fotos, existencias y precios con EF Core (solo lectura)
   ├─ FotosVideo         valida y entrega las fotos de datos/imagenes (producto_imagenes.Archivo)
   ├─ SeleccionVideo     modalidad, filtros, destacados y orden (ids reales)
   ├─ AlmacenVideos      configuración, destacados e historial en datos/videos (fuera del esquema de la BD)
   └─ RenderizadorVideos cola de trabajos → node scripts/render.mjs
         │  props JSON + URLs temporales /videos-medios/{token}/…  (el token solo vale para ese render)
Remotion (esta carpeta)
   ├─ src/PromoCarrusel.tsx   composición: intro → escenas → cierre, transiciones y audio
   ├─ src/escenas/            Intro, EscenaProducto, Cierre
   ├─ src/componentes/        Fondo, Explosion, Rayos, Destello, Confeti, EtiquetaPrecio
   └─ scripts/render.mjs      bundle (con caché) + renderMedia (h264, yuv420p, bt709, AAC)
```

Composiciones (mismo diseño, distinta zona segura): `InstagramStories`, `InstagramReels`, `TikTok`, `FacebookReels`, `WhatsAppStatus`.

### Editor de anuncios (vista previa sin render)

```
Navegador (wwwroot/js/videos-anuncio.js)
   │  POST /api/videos/anuncios/vista  → valida el storyboard editado y devuelve las props (precio y fotos de la BD)
   │  GET  /api/videos/editor/archivo/reproductor.js|.css  (este paquete, dist/reproductor)
   │  GET  /api/videos/editor/public/audio/*.wav          (música y efectos incluidos)
   └─ window.PCReproductor.montar(el, props) → @remotion/player con la composición «Anuncio» (src/anuncio)
```

El reproductor (`reproductor/reproductor.tsx`) usa exactamente los mismos componentes que el render: lo que se ve en el
editor es lo que saldrá en el MP4. Cada edición solo cambia las props, no se renderiza nada.

## De dónde sale cada dato

| En el video | Tabla / campo real |
|---|---|
| Nombre | `productos.Nombre` |
| Precio de venta (MXN) | `productos.PrecioObjetivo` («precio de venta» de la app). Si es 0, el juguete no entra. |
| Precio promocional + precio anterior | `precios_producto` vigente de la plataforma elegida en la configuración: `Promocional` y `Sugerido` (solo si Promocional < Sugerido). Desactivado por defecto. |
| «En tiendas $X» tachado | `productos.PrecioMexico`, solo si es mayor que el precio de venta (mismo criterio que «Preparar publicación»). No se calcula % de descuento. |
| Fotografía | `producto_imagenes` (la marcada `Principal`; si su archivo falta o no es imagen válida, la siguiente original válida) → archivo en `datos/imagenes`. |
| Categoría | `productos.Categoria` (vacía = «Sin categoría»). |
| Activo | `productos.EstadoComercial` ≠ `retirado` (los juguetes eliminados se borran de la tabla). |
| Disponible | piezas vendibles con `Ventas.DisponibleVentaAsync` (lotes comercializables − vendidas/apartadas no canceladas). |
| Novedades | `productos.FechaIngreso` (o `CreadoUtc` si no hay). |

No hay campo de «destacado» en la BD y el esquema no se modifica: los destacados se guardan en `datos/videos/configuracion.json`.

## Música y efectos

- Incluidos: `public/audio/*.wav`, **sintetizados por `scripts/generar-audio.mjs`** (código propio, sin muestras de terceros), por lo que se pueden usar comercialmente.
- Se puede subir una pista propia desde la aplicación; se pide confirmar que tiene licencia de uso comercial.
- Música y efectos se activan o desactivan en la configuración.
- Fuentes: Luckiest Guy y Baloo 2; para la identidad visual de los anuncios también Bebas Neue, Montserrat, Fredoka y Playfair Display. Todas son paquetes `@fontsource` con licencia SIL OFL 1.1 (uso comercial permitido) y se incluyen localmente: el render no necesita internet.

## Desarrollo

```powershell
npm run studio      # Remotion Studio (sin juguetes: los datos reales solo llegan desde la app)
npm run typecheck
npm run reproductor # reconstruye dist/reproductor después de cambiar src/anuncio o reproductor/
node scripts/render.mjs --entrada trabajo.json --salida prueba.mp4 [--escala 0.5]
```

Variables:
- `REMOTION_GL` (por defecto `angle`; usa `swangle` si la computadora no tiene GPU utilizable).
- `REMOTION_BROWSER` (opcional): ruta a un Chrome Headless Shell ya instalado, si `npx remotion browser ensure` no puede descargarlo.

### Exportación y verificación (anuncios)

`render.mjs` exporta H.264 (yuv420p, BT.709) con audio AAC obligatorio (`enforceAudioTrack`) y, al terminar, mide el
archivo con el `ffprobe` incluido en `@remotion/cli`. La aplicación compara la medición con la especificación
(1080 × 1920, 30 FPS, duración, audio sincronizado) y no entrega el archivo si no cumple.

La composición «Anuncio» se niega a renderizar si un texto quedaría por debajo de 48 px (`src/anuncio/calidad.ts`);
el editor hace la misma revisión antes de exportar.

Licencia de Remotion: gratuita para personas y empresas de hasta 3 empleados; empresas más grandes requieren licencia (https://remotion.dev/license).
