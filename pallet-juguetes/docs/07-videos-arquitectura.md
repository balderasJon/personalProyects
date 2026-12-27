# Videos promocionales · Fase 2: arquitectura

Fecha: 2026-12-27 · Base: diagnóstico de la Fase 1 (`docs/06-videos-diagnostico.md`).

## 1. Principios

1. **Evolucionar, no reemplazar.** Remotion, la cola de render, el catálogo de productos y el almacenamiento actuales se conservan. El modo de video actual (carrusel) sigue funcionando sin cambios.
2. **Motor creativo independiente del renderizador.** Su única salida es un **storyboard JSON**. Remotion solo sabe dibujar storyboards y no sabe quién los escribió (Claude, reglas o el usuario en el editor).
3. **Catálogo cerrado.**
   - Escenas, animaciones, cámaras, transiciones, efectos, música, sonidos, canales y perfiles son identificadores de una lista fija (`CatalogoCreativo.cs`).
   - Nada que escriba el modelo se ejecuta como código, HTML o CSS.
4. **Datos reales.**
   - El storyboard no lleva precios, URLs ni estilos.
   - Precio y fotos los agrega el backend desde la BD. El aspecto lo pone la identidad visual configurada.
5. **Un solo documento para todo.** El mismo storyboard validado alimenta la vista previa en el navegador (sin render) y el MP4 final.

## 2. Componentes

| # | Componente | Responsabilidad | Implementación | Estado |
|---|---|---|---|---|
| 1 | Product Asset Manager | Productos aptos, fotos originales con id, descripción, precio de la BD | `CatalogoVideo`, `FotosVideo`, `ContextoStoryboard` | Existente + Fase 2 (ids de foto y contexto) |
| 2 | Creative Intelligence Engine | 3 propuestas por producto y perfil. Regeneración de una escena | C#: `MotorCreativo` (Claude) + `GeneradorPorReglas` (sin IA) | Fase 4 |
| 3 | Advertisement Storyboard Engine | Modelo, catálogo, esquema JSON y validación | `Servicios/Videos/Storyboard/*` | **Fase 2 ✔** |
| 4 | Scene Composition Engine | Dibuja cada tipo de escena | Remotion: `AnuncioVideo` + 6 escenas | Fase 3 |
| 5 | Motion Graphics Engine | Efectos, cámaras, entradas y salidas, animación de texto | Remotion: biblioteca `efectos/` | Fase 3 |
| 6 | Audio Composition Engine | Pista por perfil, rejilla rítmica, efectos de sonido | Remotion + `generar-audio.mjs` | Fase 3 |
| 7 | Video Rendering Engine | Cola, progreso, cancelación, MP4 | `RenderizadorVideos` + `render.mjs` | Existente; se amplía en la Fase 7 |
| 8 | Video Preview and Editor | Reproducir y editar el storyboard sin renderizar | Navegador: `@remotion/player` con las mismas escenas | Fase 6 |
| 9 | Export Manager | Formatos, zonas seguras, historial, descarga | `AlmacenVideos` + endpoints | Existente; se amplía en la Fase 8 |
| — | Identidad visual | Marca, logo, colores, tipografías, estilo, cierre, contacto, CTA | `ConfiguracionVideo` → `IdentidadVisual` | Fase 5 |

## 3. Flujos

```
A. Propuestas (Fase 4)
   Usuario elige productos, perfil y duración
     → Asset Manager arma el contexto real (productos aptos, fotos, canales configurados)
     → Motor creativo: Claude con el esquema JSON como formato obligatorio
          (si no hay clave o falla: generador por reglas)
     → Validador: cada propuesta se valida
          (si una falla: un reintento con la lista de errores; si vuelve a fallar se descarta)
     → 3 storyboards válidos al editor

B. Edición y vista previa (Fase 6). Sin render.
   Cambio de texto, animación o música en el editor
     → POST /storyboard/validar (milisegundos) → storyboard normalizado
     → el reproductor del navegador lo muestra al instante con las mismas escenas de Remotion
   Regenerar una escena
     → motor creativo solo para esa escena → validar → reemplaza solo esa escena

C. Exportación (Fases 7 y 8)
   Storyboard validado + formato
     → backend agrega precio, fotos (URL con token) e identidad
     → cola → render.mjs (Remotion + FFmpeg incluido)
     → MP4 1080×1920 · 30 FPS · H.264 · AAC → historial
```

## 4. Storyboard (versión 1)

Definición: `Servicios/Videos/Storyboard/ModeloStoryboard.cs`. Espejo en TypeScript: `video-promos/src/storyboard/tipos.ts`. Esquema JSON: `GET /api/videos/storyboard/esquema`.

```json
{
  "version": 1,
  "tipoAnuncio": "producto_individual",
  "perfil": "explosivo",
  "titulo": "Robot al rescate",
  "duracionSeg": 12.35,
  "musica": { "pista": "energica", "volumen": 0.4 },
  "escenas": [
    { "id": "e1", "tipo": "hook", "duracionSeg": 1.5, "textoPrincipal": "¿Listo para la aventura?",
      "animacionTexto": "rebote", "entrada": "escala_rebote", "salida": "ninguna", "camara": "zoom_in",
      "transicion": "destello", "efectos": ["rayos"], "sonidos": ["impacto"] },
    { "id": "e2", "tipo": "exhibicion", "duracionSeg": 3, "productoId": "<id real>", "fotoId": "<id real>",
      "textoPrincipal": "Robot Max", "camara": "zoom_in", "transicion": "zoom", "efectos": [], "sonidos": [] },
    { "id": "e4", "tipo": "precio", "duracionSeg": 2.5, "productoId": "<id real>", "fotoId": "<id real>",
      "efectos": ["confeti", "explosion_comic"], "sonidos": ["pop"] },
    { "id": "e5", "tipo": "llamado", "duracionSeg": 2, "textoPrincipal": "¡Pídelo hoy!", "efectos": ["anillo_pulso"] },
    { "id": "e6", "tipo": "cierre_marca", "duracionSeg": 2 }
  ],
  "cta": { "texto": "Escríbenos por WhatsApp", "canal": "whatsapp" }
}
```

Cada campo pedido en el requerimiento tiene su lugar:

| Pedido | Campo |
|---|---|
| Tipo de anuncio | `tipoAnuncio` |
| Duración total | `duracionSeg` (el validador la recalcula) |
| Escenas y duración de cada una | `escenas[]`, `escenas[].duracionSeg` |
| Fotografía asignada | `productoId` + `fotoId` (ids reales) |
| Texto principal y secundario | `textoPrincipal`, `textoSecundario` |
| Entrada y salida | `entrada`, `salida` |
| Movimiento de cámara | `camara` |
| Transición | `transicion` |
| Música | `musica` |
| Efectos de sonido | `sonidos` |
| Llamado a la acción | escena `llamado` + `cta` |

## 5. Catálogo controlado (`CatalogoCreativo.cs`)

| Lista | Identificadores |
|---|---|
| Tipos de anuncio | `producto_individual`, `carrusel` |
| Escenas → componente | `hook`→HookScene · `exhibicion`→ProductShowcaseScene · `detalle`→ProductDetailScene · `precio`→PriceRevealScene · `llamado`→CallToActionScene · `cierre_marca`→BrandOutroScene |
| Entradas | `aparecer`, `deslizar_arriba`, `deslizar_lado`, `escala_rebote`, `revelado_mascara`, `enfoque` |
| Salidas | `ninguna`, `desvanecer`, `deslizar_arriba`, `deslizar_lado`, `escala_salida` |
| Cámara | `estatica`, `zoom_in`, `zoom_out`, `paneo_horizontal`, `paneo_vertical`, `parallax` |
| Transiciones (s) | `corte` 0 · `fundido` 0.5 · `deslizar` 0.45 · `barrido` 0.45 · `zoom` 0.4 · `destello` 0.3 · `circular` 0.5 |
| Efectos (12) | `destellos`, `particulas`, `confeti`, `rayos`, `explosion_comic`, `brillo_barrido`, `fondo_dinamico`, `profundidad`, `luces_bokeh`, `lineas_velocidad`, `anillo_pulso`, `vineta` |
| Texto | `palabra_a_palabra`, `rebote`, `mascara`, `maquina`, `aparecer` |
| Música (BPM) | `energica` 128 · `cinematica` 90 · `alegre` 120 · `elegante` 100 · `propia` · `ninguna` |
| Sonidos | `whoosh`, `pop`, `destello`, `tada`, `impacto`, `clic`, `subida` |
| Canales CTA | `whatsapp`, `telefono`, `mensaje_directo`, `ninguno` |
| Perfiles | `explosivo`, `cinematico`, `divertido`, `premium` (cada uno con música, transiciones, entradas, cámaras, efectos y textos preferidos) |

Cada elemento tiene una **finalidad visual** documentada en el propio catálogo. El catálogo completo se consulta en `GET /api/videos/storyboard/catalogo`.

## 6. Reglas del validador (`ValidadorStoryboard.cs`)

| Grupo | Regla |
|---|---|
| Estructura | Versión 1. Tipo de anuncio y perfil del catálogo. De 2 a 14 escenas con ids únicos |
| Narrativa | Empieza con `hook` y termina con `cierre_marca`. Incluye `llamado` y al menos una `exhibicion`. Un solo gancho y un solo cierre. `producto_individual` = 1 juguete; `carrusel` ≥ 2. Si no hay escena de precio, da un aviso |
| Catálogo | Todo identificador debe existir. Máximo 2 efectos y 2 sonidos por escena. Si un campo falta, se usa el predeterminado (`aparecer`, `ninguna`, `estatica`, `corte`) |
| Datos reales | `productoId` debe estar en la selección y ser apto. `fotoId` debe ser una foto original de ese producto. La escena `precio` exige precio de venta > 0. El precio nunca viaja en el storyboard |
| Textos | Longitud máxima por tipo de escena. No se permiten `$`, `%`, enlaces, usuarios ni marcado. Tampoco **números** que no estén en el nombre, la descripción o la categoría. No puede afirmar descuentos, envíos, existencias, garantías, rankings o plazos si no aparecen en los datos. «Oferta» y «promoción» solo con precio de comparación real |
| Tiempos | Duración mínima y máxima por tipo de escena. Las transiciones deben caber en sus escenas. Total entre 6 y 60 s, recalculado como suma de escenas menos traslapes |
| CTA | Texto obligatorio. El canal `whatsapp` o `telefono` debe estar configurado en la identidad |

Resultado: `errores` (impiden usarlo), `avisos` (se corrigió algo menor) y el storyboard `normalizado`.

## 7. Seguridad

- **Salida estructurada obligatoria.** El modelo responde con una herramienta cuyo `input_schema` es el esquema del storyboard, con los ids de productos y fotos limitados a los reales.
- **Validación siempre, venga de donde venga.** Aunque el esquema limite la forma, todo storyboard pasa por el validador.
- **El modelo no ve precios ni URLs.** Solo recibe nombre, descripción, categoría y condición. No puede escribir precios en el video.
- **Clave de API fuera del repositorio.** Se lee de una variable de entorno o de los *user secrets* del equipo.
- **Medios con token.** Las fotos llegan al render con el mecanismo actual: token aleatorio válido solo durante ese trabajo.

## 8. Dependencias

No se instaló nada en esta fase.

| Dependencia | Fase | Justificación | Costo |
|---|---|---|---|
| `@remotion/player` 4.0.549 | 6 | Vista previa en el navegador sin render. Se reproducen las mismas escenas de Remotion | **Ninguno nuevo**: ya se instala hoy como dependencia interna de `@remotion/cli` y `@remotion/studio`; solo se declara |
| `esbuild` 0.28.1 | 6 | Empaquetar el editor (React) para la SPA, que no tiene paso de compilación. El paquete se construye en `npm install`, igual que hoy se genera el audio | **Ninguno nuevo**: ya viene con `@remotion/bundler` |
| API de Claude | 4 | Propuestas creativas | Llamada HTTP desde C# con `HttpClient`, sin SDK. Requiere clave e internet; sin clave funciona el generador por reglas |
| `@remotion/shapes` | — | Declarada y sin uso (Fase 1, P10) | Se propone quitarla en la Fase 3 |

## 9. Entregado en la Fase 2

| Archivo | Contenido |
|---|---|
| `Servicios/Videos/Storyboard/CatalogoCreativo.cs` | Catálogo controlado y perfiles |
| `Servicios/Videos/Storyboard/ModeloStoryboard.cs` | Modelo del storyboard y del contexto |
| `Servicios/Videos/Storyboard/ValidadorStoryboard.cs` | Reglas de validación y normalización |
| `Servicios/Videos/Storyboard/EsquemaStoryboard.cs` | Esquema JSON generado desde el catálogo |
| `Servicios/Videos/Storyboard/ContextoStoryboard.cs` | Contexto con datos reales de la BD |
| `Endpoints/StoryboardApi.cs` | `GET /api/videos/storyboard/catalogo`, `GET …/esquema`, `POST …/validar` |
| `Endpoints/VideosApi.cs` | Registro de los endpoints. `fotos` con id en `/api/videos/productos` (campo nuevo; no se quitó nada) |
| `video-promos/src/storyboard/catalogo.ts` | Copia generada del catálogo para Remotion |
| `video-promos/src/storyboard/tipos.ts` | Tipos del storyboard. TypeScript rechaza ids inexistentes en compilación |
| `tests/.../Unitarias/StoryboardTests.cs` | 20 pruebas: catálogo, datos reales, textos, narrativa, tiempos, CTA, esquema y contrato C#↔TS |
| `tests/.../Integracion/StoryboardApiTests.cs` | Endpoints con un producto y foto reales |

**Resultado: 126/126 pruebas aprobadas** con .NET 8. `tsc --noEmit` sin errores. El video actual no cambia.
