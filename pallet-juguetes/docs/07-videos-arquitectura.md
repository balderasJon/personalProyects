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
| API de Claude | 4 | Propuestas creativas | **Cambió en la Fase 4**: se usa el SDK oficial (NuGet `Anthropic`) en lugar de `HttpClient`; ver la sección Fase 4. Requiere clave e internet; sin clave funciona el generador por reglas |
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

---

# Fase 3 · Catálogo de escenas, efectos y audio (Remotion)

Fecha: 2026-12-27. Nueva composición **«Anuncio»**: dibuja un storyboard validado. El video actual (composiciones por red social) **no cambia**.

## Escenas (`video-promos/src/anuncio/escenas/`)

| Tipo en el storyboard | Componente | Qué muestra |
|---|---|---|
| `hook` | HookScene | Frase grande (hasta 160 px) para detener el scroll. Si trae foto, muestra un adelanto del producto |
| `exhibicion` | ProductShowcaseScene | Foto original como protagonista y texto principal debajo, juntos y centrados en la zona segura |
| `detalle` | ProductDetailScene | Foto con movimiento de cámara, categoría real (de la BD) y panel con la característica |
| `precio` | PriceRevealScene | Precio **de la BD**: sube contando hasta el valor exacto. Precio de comparación tachado solo si existe en la BD. Sin porcentajes |
| `llamado` | CallToActionScene | Llamado a la acción y botón con el canal configurado (WhatsApp o teléfono) y su número |
| `cierre_marca` | BrandOutroScene | Logo, nombre y contactos **solo si están configurados**. Si no, cierra con el llamado. Oscurecimiento final suave, sin corte brusco |

Todas comparten `Marco.tsx`, que dibuja por capas: fondo del perfil → foto desenfocada → efectos de fondo → contenido (dentro de la zona segura) → efectos de frente.

## Motion Graphics

| Grupo | Implementación | Identificadores |
|---|---|---|
| Efectos (12) | `efectos.tsx` | Fondo: `fondo_dinamico`, `luces_bokeh`, `profundidad`, `rayos`, `explosion_comic`, `lineas_velocidad`.<br>Frente: `destellos`, `particulas`, `confeti`, `brillo_barrido`, `anillo_pulso`, `vineta` |
| Cámara | `movimiento.ts` | `zoom_in`, `zoom_out`, `paneo_horizontal`, `paneo_vertical`, `parallax` (la foto y su fondo se mueven en sentidos opuestos), `estatica` |
| Entradas y salidas | `movimiento.ts` | Las 6 entradas y 5 salidas del catálogo. Los resortes dependen del perfil: el premium es sereno, el explosivo rebota |
| Texto | `TextoAnimado.tsx` | `palabra_a_palabra`, `rebote`, `mascara`, `maquina`, `aparecer`. El tamaño se ajusta para que cada renglón quepa en el ancho |
| Transiciones | `transiciones.tsx` | `fundido`, `deslizar`, `barrido` y `circular` con `@remotion/transitions` (ya instalado). `zoom` y `destello` son propias, en CSS (sin shaders), para que rendericen igual en cualquier equipo. `corte` no lleva transición |
| Estilo por perfil | `estilo.ts` + `FondoEscena` | Tipografía, mayúsculas, sombras, radios, bordes de foto y fondo propio para cada uno de los 4 perfiles |

**Fotografías** (`FotoProducto.tsx`): se mide el tamaño real de la imagen antes de dibujarla y se calcula el tamaño que respeta su proporción. No se estira ni se recorta. La ampliación máxima es 2.5×, para no pixelar fotos pequeñas.

**Identidad**: todos los colores salen de `identidad.colores` (fondo, primario, secundario, acento, texto). El código no tiene nombres comerciales. Si no hay identidad configurada, se usan colores neutros.

## Audio

- Nuevas pistas `musica-energica` (128 BPM), `musica-cinematica` (90), `musica-alegre` (120) y `musica-elegante` (100), además de la pista propia del usuario.
- Nuevos efectos de sonido: `impacto`, `clic` y `subida`.
- Todo se sintetiza en `generar-audio.mjs` con código propio, sin muestras de terceros, en unos 2 s durante `npm install`.
- Cada sonido suena en el momento de su animación. Por ejemplo, el «pop» coincide con el cuadro en que termina de revelarse el precio y la «subida» termina justo antes.
- La música entra y sale con fundido.

## Dependencias

- No se agregó ninguna.
- Se quitó `@remotion/shapes` de las dependencias declaradas porque el código no la usa. Sigue instalándose como dependencia interna de Remotion Studio, así que `npm ci` funciona igual. Verificado con `npm ci --dry-run`.

## Pruebas de la Fase 3

| Prueba | Resultado |
|---|---|
| `tsc --noEmit` | Sin errores. Los mapas escena→componente y efecto→componente son `Record` sobre los tipos del catálogo, así que si falta uno, el proyecto no compila |
| Render perfil explosivo (6 escenas, 1 producto) | MP4 H.264 1080×1920, 30 FPS, AAC; 11.54 s; ~48 s de render en el contenedor de pruebas (4 núcleos) |
| Render premium, cinemático y divertido (carrusel e individual) | Correctos. Fotos vertical (800×1000), horizontal (1200×700) y cuadrada (900×900) sin deformación |
| Revisión cuadro por cuadro (hojas de contacto) | Textos dentro de la zona segura. Se corrigieron dos detalles: la máscara cortaba los acentos y sobraba espacio entre la foto horizontal y su texto |
| Pruebas .NET | Sin cambios en C#; siguen pasando todas |

**Pendiente por fase:** conectar la composición con el backend (render de un storyboard desde la aplicación) en las Fases 7 y 8, la identidad visual configurable en la Fase 5 y el editor con vista previa en la Fase 6.

---

# Fase 4 · Motor creativo (Creative Intelligence Engine)

## Flujo

```
Solicitud (juguetes, perfil, tipo, duración)
   │
   ├─ ContextoStoryboard: datos reales de la BD (nombre, marca, categoría, descripción, ids de fotos,
   │  si hay precio de comparación) y canales configurados
   │
   ├─ ¿Claude configurado? ── sí ─► MotorCreativo pide 3 propuestas con salida estructurada
   │                                 (JSON con la forma del esquema; ids reales como enum)
   │                                     │
   │                                     ├─ ValidadorStoryboard revisa cada propuesta
   │                                     ├─ las inválidas se piden otra vez, una sola vez, con la lista de errores
   │                                     └─ si Claude falla (sin conexión, límite, rechazo) se avisa y se sigue
   │
   └─ GeneradorPorReglas completa lo que falte hasta tener 3 propuestas válidas
```

El resultado siempre son storyboards **validados**. Cada propuesta indica su fuente: `claude` o `reglas`. La respuesta global dice `claude`, `mixta` o `reglas`.

## Qué recibe Claude y qué no

| Recibe | No recibe |
|---|---|
| Nombre, marca, categoría y descripción del juguete | Precios, costos, existencias |
| Ids de las fotos (no las imágenes ni sus URLs) | URLs, tokens, datos de contacto |
| Si existe un precio de comparación (sí/no) | Información de clientes o ventas |
| Perfil, tipo de anuncio, duración, canales configurados (sí/no) | Correo, teléfono o nombre del negocio |

El precio lo pone el renderizador desde la BD en la escena «precio». Claude no puede escribirlo: el validador rechaza números que no estén en los datos del producto y el signo `$`.

## Controles contra contenido inventado o instrucciones arbitrarias

1. **Salida estructurada**: la respuesta solo puede ser JSON con la forma del esquema del storyboard. Las animaciones, efectos, cámaras, transiciones, sonidos, perfiles, productos y fotos son `enum`: el modelo no puede nombrar algo fuera del catálogo.
2. **Validador**: el mismo de la Fase 2 revisa textos, narrativa, tiempos y canales. Rechaza promociones, descuentos, envíos, existencias, garantías y números que no estén en los datos.
3. **Instrucciones**: el mensaje de sistema prohíbe inventar características, promociones, descuentos, existencias o beneficios, y pide textos cortos y 3 ganchos con ángulos distintos.
4. **Sin ejecución**: el JSON se deserializa a clases C#. No se evalúa código ni se arma HTML con él.

El esquema que se envía al modelo es una variante del de la Fase 2 (`EsquemaStoryboard.ParaModelo`). Quita lo que la salida estructurada no admite (longitudes, rangos, patrones, límites de arreglos) y vuelve obligatorias todas las propiedades; las opcionales aceptan `null`. Esos límites los sigue revisando el validador.

## Generador por reglas (sin Claude)

- 3 propuestas por perfil, con ganchos neutros distintos («¿Buscas un regalo?», «¡Mira esto!», «Elige tu favorito»…), que no afirman nada del producto.
- Textos tomados solo de los datos. La exhibición muestra el nombre y la marca. El detalle usa la primera frase de la descripción cuando es corta y no lleva símbolos; si no, la categoría; si no hay ninguna, se omite la escena.
- Toma del perfil las animaciones, entradas, cámaras, transiciones, efectos y la música.
- Ajusta la duración de exhibición, detalle y precio, dentro de sus límites, para acercarse a la duración pedida.
- Canal del llamado: WhatsApp si está configurado, si no teléfono, si no mensaje directo.

## Regenerar una escena

`POST /api/videos/creativo/regenerar-escena` cambia **solo** la escena indicada; el resto del storyboard no cambia. Con Claude, el esquema fija el `id` y el `tipo` de la escena, y se puede agregar una indicación de estilo («más divertido»). Sin Claude, se genera una variante por reglas que cambia la animación, la entrada, la cámara, la transición y el efecto, y el texto cuando hay otra frase neutra disponible. En ambos casos la escena pasa por el validador.

## Endpoints (requieren sesión, como el resto de `/api/videos`)

| Método | Ruta | Entrada | Salida |
|---|---|---|---|
| GET | `/api/videos/creativo/estado` | — | `claude` (sí/no), `modelo`, `mensaje` |
| POST | `/api/videos/creativo/propuestas` | `productos` (1–5 ids), `perfil`, `tipoAnuncio` (opcional), `duracionSeg` (6–60, por defecto 15) | `fuente`, `modelo`, `avisos`, `propuestas[]` con `fuente`, `storyboard` y `avisos` |
| POST | `/api/videos/creativo/regenerar-escena` | `productos`, `storyboard`, `escenaId`, `indicacion` (opcional) | `fuente`, `storyboard`, `avisos` |

## Configuración

| Clave | Valor por defecto | Uso |
|---|---|---|
| `Videos:Claude:Habilitado` | `true` | `false` apaga Claude aunque haya credenciales |
| `Videos:Claude:Modelo` | `claude-opus-5-6` | Modelo a usar |
| `Videos:Claude:Esfuerzo` | `medium` | `low`, `medium`, `high` o `max`: profundidad de razonamiento y costo |
| `Videos:Claude:ApiKey` | — | Solo en *user-secrets* del equipo; **nunca** en `appsettings.json` ni en el repositorio |

Credenciales, en orden de preferencia:

```bash
ant auth login   # or set ANTHROPIC_API_KEY, ant CLI: https://platform.claude.com/docs/en/cli-sdks-libraries/cli/quickstart
```

Alternativa con *user-secrets* (queda en el perfil del usuario, fuera del repositorio):

```bash
dotnet user-secrets set "Videos:Claude:ApiKey" "<clave>" --project src/PalletControl
```

**Requisito del modelo predeterminado**: `claude-opus-5-6` requiere que la organización de Anthropic tenga **retención de datos de 30 días**. Si la organización trabaja con retención cero, configura `Videos:Claude:Modelo` = `claude-opus-5-5`.

**Respaldo ante rechazos**: la solicitud activa el respaldo del servidor (`fallbacks: "default"`, beta `server-side-fallback-2026-07-01`). Si un filtro de seguridad rechaza la solicitud, Anthropic la reintenta con el modelo recomendado. Si aun así no hay respuesta, se usa el generador por reglas.

## Manejo de errores

| Situación | Resultado |
|---|---|
| Sin credenciales o `Habilitado=false` | Reglas, con el aviso «Claude no está configurado» |
| Clave inválida, sin conexión, límite de solicitudes, servicio caído | Reglas, con el aviso correspondiente. El SDK reintenta 2 veces los errores transitorios |
| Rechazo, respuesta incompleta o fuera de formato | Reglas, con aviso |
| Propuesta con errores de validación | Un reintento con la lista de errores; lo que siga inválido se completa con reglas |
| Juguete sin foto, sin precio, retirado o agotado | 400 con el número de juguetes no aptos |

## Dependencia agregada

| Paquete | Versión | Justificación |
|---|---|---|
| `Anthropic` (NuGet) | 13.25.0 | SDK oficial de Anthropic para .NET. Ya trae los reintentos con espera, los errores tipados (límite, autenticación, servidor, red), la salida estructurada y la lectura de credenciales de `ant auth login`. Con `HttpClient` habría que reimplementar todo eso y mantenerlo al día con la API. Solo lo usa `ModeloClaude.cs`, detrás de la interfaz `IModeloCreativo` |

## Archivos

| Archivo | Contenido |
|---|---|
| `Servicios/Videos/Creativo/ModeloClaude.cs` | `IModeloCreativo` y su implementación con el SDK |
| `Servicios/Videos/Creativo/MotorCreativo.cs` | Instrucciones, esquemas, validación, reintento y respaldo |
| `Servicios/Videos/Creativo/GeneradorPorReglas.cs` | Propuestas y variantes de escena sin IA |
| `Servicios/Videos/Creativo/SolicitudCreativa.cs` | Datos de la solicitud |
| `Endpoints/CreativoApi.cs` | Endpoints `/api/videos/creativo/*` |
| `Servicios/Videos/Storyboard/EsquemaStoryboard.cs` | + `ParaModelo` (esquema para la salida estructurada) |
| `Program.cs`, `PalletControl.csproj` | Registro de servicios; `UserSecretsId` y carga de *user-secrets* también en Production (ahí se guarda la clave) |
| `Servicios/Videos/Storyboard/ModeloStoryboard.cs`, `ContextoStoryboard.cs`, `ValidadorStoryboard.cs` | El contexto incluye la foto principal y la marca; la marca cuenta como dato real en la validación de textos |

## Pruebas de la Fase 4

Las pruebas **nunca** llaman a Claude: la fábrica de pruebas pone `Videos:Claude:Habilitado=false` y las unitarias usan un modelo simulado.

- `MotorCreativoTests` (12 pruebas): 3 propuestas válidas de Claude; al modelo no se le envían precios; una propuesta inválida (envío gratis, `$999`, número inventado) provoca un reintento con los errores y se completa con reglas; un fallo de Claude cae a reglas con aviso; sin Claude no se llama al modelo; reglas con 4 perfiles × (individual, individual sin descripción, carrusel) × (con y sin WhatsApp), todas válidas y con ganchos distintos; regenerar con Claude cambia solo esa escena; regenerar sin Claude da una variante válida y distinta de cada escena; el esquema para el modelo no lleva palabras clave no admitidas; configuración de `ModeloClaude`.
- `CreativoApiTests` (integración): propuestas individual y carrusel, regenerar escena y errores 400 y 404.
- **Verificado con la app corriendo**: con una clave falsa en *user-secrets*, `estado` reporta Claude activo. La solicitud real llegó al servicio de Anthropic, que respondió «no autorizado»; el motor lo avisó y entregó 3 propuestas por reglas en 0.5 s. También se verificó que el SDK arma la solicitud esperada: modelo, `output_config` con esfuerzo y esquema, `fallbacks` y beta.
- **No probado**: una generación exitosa con Claude, porque requiere una clave válida. Es la primera prueba a hacer en el equipo del negocio una vez configurada la clave.
