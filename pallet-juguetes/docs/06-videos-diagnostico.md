# Videos promocionales · Fase 1: diagnóstico técnico

Fecha: 2026-12-27 · Alcance: módulo «Videos promocionales» (commit `f25ffd6`) · Sin cambios de código en esta fase.

Método: lectura completa del código del módulo (backend, interfaz y proyecto de render), instalación de sus dependencias en una copia aparte, **render real de un video de prueba** (3 juguetes con fotos sintéticas, formato Instagram Reels) y revisión del MP4 resultante cuadro por cuadro y con `ffprobe`. Pruebas automáticas del repositorio: **105/105 aprobadas** con .NET 8.

---

## 1. Resumen ejecutivo

| Tema | Hallazgo |
|---|---|
| Motor de video | **Remotion 4.0.549** (React 19 + TypeScript). No hay FFmpeg ni MoviePy en el código propio: el FFmpeg que codifica el MP4 viene **incluido dentro de Remotion** (`@remotion/compositor`, binarios `ffmpeg`/`ffprobe`). |
| ¿Sirve como base profesional? | **Sí.** El render funciona, es determinista y ya cumple la especificación de exportación pedida (1080 × 1920, 30 FPS, H.264, AAC). Se recomienda **evolucionarlo, no reemplazarlo**. |
| Problema principal | Todas las escenas de producto usan **la misma plantilla** (tarjeta centrada + nombre + precio) y el movimiento es mínimo. Por eso el resultado se percibe como presentación de fotos. |
| Causa de fondo | La estructura del video está **fija en el código** (intro → N productos → cierre). No existe un storyboard ni un catálogo de escenas, así que no se puede variar la narrativa, editar una escena o generar propuestas. |
| Datos sin aprovechar | La descripción del juguete y sus fotos adicionales **se consultan pero no llegan al video**. |
| Previsualización | Cada vista previa es un **render completo** (media resolución, primeros 4 juguetes). Cualquier cambio obliga a renderizar de nuevo. |
| Inteligencia artificial | No existe. No hay integración con Claude ni con otro modelo. |

---

## 2. Arquitectura actual (verificada en el código)

### 2.1 Lenguajes y frameworks

| Capa | Tecnología | Archivos |
|---|---|---|
| Backend | C# · ASP.NET Core 8 (Minimal API) · EF Core 8 + SQLite | `Servicios/Videos/*.cs` (6 archivos), `Endpoints/VideosApi.cs` |
| Interfaz | JavaScript sin framework (misma SPA de la app) | `wwwroot/js/videos.js`, `wwwroot/css/videos.css` |
| Render | Node.js · Remotion 4.0.549 · React 19.3.1 · TypeScript 7.0.2 | `video-promos/` |
| Fuentes | Luckiest Guy y Baloo 2 (`@fontsource`, locales) | `video-promos/src/tema.ts` |
| Pruebas | xUnit (integración) · `tsc --noEmit` | `tests/.../VideosTests.cs` (2 pruebas) |

### 2.2 Flujo

```
Navegador (videos.js)
  │  /api/videos/*  (sesión)
ASP.NET Core
  ├─ CatalogoVideo       lee productos, fotos, existencias y precios (solo lectura)
  ├─ FotosVideo          valida fotos originales (firma real del archivo)
  ├─ SeleccionVideo      modalidad, filtros, destacados, orden, límite
  ├─ AlmacenVideos       datos/videos: configuración, historial, logo, música, MP4
  └─ RenderizadorVideos  cola (1 trabajo a la vez) → node scripts/render.mjs
        │ trabajo.json { composicion, props } + URLs temporales con token
Remotion (video-promos)
  ├─ render.mjs          bundle con caché por huella + renderMedia
  ├─ PromoCarrusel.tsx   secuencia fija: Intro → EscenaProducto × N → Cierre
  └─ escenas/ componentes/ tema.ts
        │ Chrome headless captura cuadros (JPEG) → FFmpeg incluido codifica
MP4 en datos/videos/salidas (final) o datos/videos/previas (últimas 5)
```

### 2.3 Respuestas a los 9 puntos de la Fase 1

1. **Lenguajes y frameworks**: ver 2.1.
2. **Arquitectura**: backend C# que consulta la BD y orquesta. Remotion es un proceso Node aparte que solo recibe datos ya validados (nunca toca la BD). La interfaz es la SPA existente.
3. **Tecnología de video**: Remotion. Las escenas son componentes React. Chrome headless toma cada cuadro y lo convierte en imagen.
4. **Procesamiento multimedia**:
   - `@remotion/renderer`, con FFmpeg incluido (verificado en `node_modules/@remotion/compositor-linux-x64-gnu/`).
   - `@remotion/transitions` (slide, wipe, flip, clockWipe).
   - El audio se genera por síntesis propia en `scripts/generar-audio.mjs`.
   - Sin dependencias multimedia en .NET.
5. **Fotografías**:
   - La tabla `producto_imagenes` indica el archivo; los archivos están en `datos/imagenes`.
   - `FotosVideo` valida que el contenido sea JPG, PNG, GIF o WEBP real y elige la principal.
   - Se entregan al render por `/videos-medios/{token}/…`, con un token aleatorio válido solo durante ese trabajo.
6. **Construcción de escenas**: secuencia fija en `PromoCarrusel.tsx`:
   - Intro de 2 s.
   - Cada producto dura 2–8 s (configurable).
   - Cierre de 3 s.
   - Transiciones de 14 cuadros que rotan entre 5 presets según el índice del producto.
7. **Mezcla de imagen, texto, música y efectos**:
   - Imagen y texto: CSS y SVG dentro de React, con fondo animado, explosión tipo cómic, rayos, destellos y confeti.
   - Música: una pista sintetizada de 16 s a 120 BPM que se repite, con entrada y salida suaves de volumen.
   - Efectos (whoosh, pop, destello, tada): colocados en cuadros fijos respecto al inicio de cada escena.
8. **Generación del MP4**:
   - `renderMedia`: H.264 (CRF 18), yuv420p, BT.709, AAC.
   - Vista previa a escala 0.5 con CRF 28.
   - Se guarda en `datos/videos/salidas` y queda registrado en `historial.json`.
   - Resultado de la prueba: `h264 1080×1920 yuv420p 30/1 · aac 48 kHz estéreo · 14.0 s · 8.1 MB`. El render tardó **39 s** en este servidor sin GPU (con GPU el tiempo varía).
9. **Limitaciones**: ver sección 4.

---

## 3. Componentes reutilizables

| Componente actual | Se conserva para | Estado |
|---|---|---|
| `CatalogoVideo` + `FotosVideo` | Product Asset Manager | Sólido: reglas de precio, existencias y fotos válidas. Solo falta enviar descripción y fotos adicionales. |
| `SeleccionVideo` | Selección de productos | Se reutiliza sin cambios. |
| `RenderizadorVideos` + `render.mjs` | Video Rendering Engine | Cola, progreso, cancelación, límite de tiempo, caché del bundle y medios con token. |
| `AlmacenVideos` + historial | Export Manager / identidad | Ya guarda configuración, logo y música fuera del esquema de la BD. |
| Zonas seguras por formato (5) | Calidad / exportación | Correctas y centralizadas. |
| `Explosion`, `Rayos`, `Destello`, `Confeti`, `Fondo`, `EtiquetaPrecio` | Motion Graphics Engine | Son la semilla del catálogo de efectos. |
| `generar-audio.mjs` | Audio Composition Engine | Audio propio, sin licencias de terceros. |
| Interfaz `videos.js` | Video Preview and Editor | La selección, la configuración y el historial se mantienen. |

---

## 4. Problemas identificados

| # | Problema | Evidencia | Impacto |
|---|---|---|---|
| P1 | Misma plantilla en todas las escenas de producto | Cuadros a 3.0, 5.6 y 10.6 s del video de prueba: idéntica composición | Efecto «presentación de fotos» |
| P2 | Movimiento casi estático tras la entrada | `EscenaProducto.tsx`: flotación ±8 px y zoom de 1.00 a 1.04 | Baja retención |
| P3 | Estructura fija, sin storyboard | `PromoCarrusel.tsx` arma la secuencia en código | No hay propuestas, perfiles ni edición por escena |
| P4 | Descripción y fotos adicionales no llegan al video | `ProductoProps` no las incluye. `ProductoVideo.Descripcion` y `FotosAdicionales` se calculan y se descartan | Se desperdicia información real del producto |
| P5 | Sin hook ni llamado a la acción por producto | Solo 4 textos globales (intro y cierre) | Mensaje comercial débil |
| P6 | Identidad visual fija en código | Colores y fuentes constantes en `tema.ts`. La configuración solo cubre nombre, logo, contactos y textos | Cambiar el estilo exige programar |
| P7 | Vista previa = render completo | `/generar` con `vistaPrevia: true` usa la misma cola | Cada ajuste cuesta un render y bloquea la cola |
| P8 | Audio sin sincronía explícita con el ritmo | Efectos en cuadros fijos. Los cortes coinciden con el tiempo de la música solo si la duración es múltiplo de 0.5 s | Cortes que pueden sentirse fuera de ritmo |
| P9 | Un solo diseño para los 5 formatos | Las 5 composiciones usan `PromoCarrusel`; solo cambian las zonas seguras | Esperado; no es un defecto |
| P10 | Dependencia declarada sin uso | `@remotion/shapes` no se importa en `src/` | Menor |
| P11 | Sin pruebas del lado de Remotion | Solo `typecheck`. 2 pruebas de backend | Riesgo al evolucionar escenas |
| P12 | Consulta N+1 de existencias | `CatalogoVideo`: `DisponibleVentaAsync` por cada producto | Lento con catálogos grandes |

**Observación de licencia (para la dirección).** El `README` de `video-promos` indica que Remotion es gratuito para personas y empresas de hasta 3 empleados, y que las empresas más grandes requieren licencia. Se recomienda confirmarlo en remotion.dev/license antes de un uso empresarial.

---

## 5. Mejoras prioritarias

1. **Storyboard JSON validado y catálogo cerrado** de escenas, animaciones, transiciones y audio. Atiende P3 y es la base de todo lo demás.
2. **Seis escenas profesionales** (Hook, Showcase, Detail, PriceReveal, CallToAction, BrandOutro) y una **biblioteca de 12 o más efectos** con propósito definido. Atiende P1, P2 y P5.
3. **Enviar al video la descripción y las fotos adicionales** reales del producto. Atiende P4.
4. **Identidad visual como datos**: colores, tipografías, estilo, cierre y CTA configurables, inyectados como props. Atiende P6.
5. **Previsualización en el navegador sin render**, reproduciendo el mismo storyboard. Cambiar un texto o una animación se ve al instante. Atiende P7.
6. **Motor creativo con Claude**, con 3 propuestas por producto y 4 perfiles, con salida estructurada y validada, más un modo sin IA basado en reglas.
7. **Rejilla rítmica**: los cortes y efectos se alinean al tempo de la pista. Atiende P8.
8. **Pruebas**: validador del storyboard, render de humo y revisión automática de la especificación del MP4. Atiende P11.

---

## 6. Propuesta de arquitectura objetivo

El motor creativo produce un **storyboard JSON**. El renderizador solo sabe dibujar storyboards. Ninguno conoce al otro.

```
                 ┌──────────────────────────────┐
 BD + archivos → │ 1 Product Asset Manager      │  CatalogoVideo + FotosVideo (+ descripción, fotos extra, proporción)
                 └──────────────┬───────────────┘
                                ▼
                 ┌──────────────────────────────┐   Claude (salida estructurada)  ─┐
                 │ 2 Creative Intelligence      │   o reglas sin IA                 │ 3 propuestas · 4 perfiles
                 └──────────────┬───────────────┘                                   │
                                ▼                                                   │
                 ┌──────────────────────────────┐                                   │
                 │ 3 Storyboard Engine          │  esquema JSON + validador C#  ◄───┘
                 │   catálogo cerrado de ids    │  (rechaza cualquier valor fuera del catálogo)
                 └──────────────┬───────────────┘
               storyboard.json  │  (mismo documento para vista previa y render)
        ┌───────────────────────┼─────────────────────────┐
        ▼                       ▼                         ▼
 8 Preview/Editor        4 Scene Composition       9 Export Manager
 (navegador, sin         5 Motion Graphics         salidas, historial,
  render; edita el       6 Audio Composition       formatos y zonas seguras
  storyboard)            (Remotion)
                                ▼
                         7 Rendering Engine  (RenderizadorVideos + render.mjs, FFmpeg incluido)
```

| Componente | Dónde vive | Nuevo o existente |
|---|---|---|
| 1 Product Asset Manager | C# `Servicios/Videos` | Existente, se amplía |
| 2 Creative Intelligence Engine | C#, nuevo servicio. Llama a la API de Claude con `HttpClient`, sin SDK nuevo, más un generador por reglas | Nuevo |
| 3 Advertisement Storyboard Engine | C#: modelo, esquema, validador y catálogo. Mismo catálogo exportado a TypeScript | Nuevo |
| 4 Scene Composition Engine | Remotion: `StoryboardVideo` dibuja escena por escena | Evoluciona `PromoCarrusel` |
| 5 Motion Graphics Engine | Remotion: biblioteca de efectos | Evoluciona `componentes/` |
| 6 Audio Composition Engine | Remotion más `generar-audio.mjs`: pistas por perfil y rejilla rítmica | Evoluciona |
| 7 Video Rendering Engine | `RenderizadorVideos` + `render.mjs` | Existente |
| 8 Video Preview and Editor | Navegador: reproductor de Remotion con las mismas escenas | Nuevo |
| 9 Export Manager | `AlmacenVideos` + endpoints | Existente, se amplía |

**Reglas de seguridad del storyboard**

- El modelo solo devuelve **identificadores de un catálogo cerrado** (por ejemplo `entrada: "zoom_in"`) y textos cortos.
- El validador C# rechaza valores fuera del catálogo, textos demasiado largos, fotos que no pertenecen al producto y precios distintos a los de la BD.
- Nunca se ejecuta código, HTML ni CSS generado por el modelo.

**Dependencias candidatas (no instaladas; se justificarán en la Fase 2)**

| Dependencia | Motivo | Estado |
|---|---|---|
| `@remotion/player` | Vista previa en el navegador sin render | Ya está en `node_modules` como dependencia interna de Remotion Studio; solo habría que declararla |
| Empaquetador para el editor | El frontend actual no tiene paso de compilación y el reproductor es React | Se evaluará reutilizar el empaquetador que Remotion ya incluye antes de agregar otro |
| API de Claude | Motor creativo | Llamada HTTP desde C#, sin SDK. Requiere una clave de API configurada en el equipo, nunca en el repositorio |

---

## 7. Decisiones pendientes del responsable

1. **Clave de API de Anthropic** para el motor creativo (Fase 4). Implica internet y costo por uso. Sin clave, el motor funciona con reglas.
2. **Licencia de Remotion** según el tamaño de la empresa (ver sección 4).
3. Aprobación de esta arquitectura para iniciar la Fase 2.
