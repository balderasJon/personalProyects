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
| — | Identidad visual | Marca, logo, colores, tipografías, estilo, cierre, contacto, CTA | `ConfiguracionVideo` → `IdentidadVisual` | **Fase 5 ✔** |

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

No se instaló nada en esta fase. (Fase 6: `@remotion/player` y `esbuild` se declararon como se previó aquí; ver la sección Fase 6.)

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

**Pendiente por fase:** conectar la composición con el backend (render de un storyboard desde la aplicación) en las Fases 7 y 8, la identidad visual configurable en la Fase 5 (hecho, ver abajo) y el editor con vista previa en la Fase 6.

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

---

# Fase 5 · Identidad visual configurable

## Qué se configura

| Elemento | Opciones | Dónde se usa |
|---|---|---|
| Colores | 5 colores (fondo, principal, secundario, acento, texto) y 5 paletas de partida | Todas las escenas del anuncio |
| Tipografía | 5 combinaciones del catálogo (ver tabla) | Títulos, textos secundarios, contacto |
| Estilo de cierre | Logo y contactos (original), Tarjeta, Minimalista | Escena `cierre_marca` |
| Logo en escenas | Sí / no (solo si hay logotipo) | Esquina superior derecha de exhibición, detalle, precio y llamado |
| Textos del llamado | Uno por canal (WhatsApp, teléfono, mensaje) y un segundo renglón opcional | Botón y texto de la escena `llamado` |

El nombre comercial, el logotipo y los contactos ya existían en la configuración general y se reutilizan; no se duplicaron. El código no contiene nombres comerciales. Los colores «originales» son el valor predeterminado y una paleta más.

**El video carrusel actual no cambia**: conserva su diseño (`tema.ts`). La identidad aplica a la composición «Anuncio».

## Reglas de validación

| Regla | Tipo | Criterio |
|---|---|---|
| Formato de color | Error | `#RRGGBB` |
| Texto sobre fondo | Error | Contraste WCAG 2.x ≥ 4.5:1 (nivel AA para texto normal) |
| Texto sobre paneles del color principal | Recomendación | ≥ 3:1 (AA para texto grande) |
| Acento (precio, botón) sobre fondo | Recomendación | ≥ 3:1 |
| Tipografía y estilo de cierre | Error | Solo ids del catálogo |
| Textos del llamado | Error | Máximo 32 caracteres (segundo renglón: 60). Mismas reglas que los textos que genera Claude: sin marcado ni enlaces, sin números, sin descuentos, envíos, regalos, existencias, garantías ni plazos. Vacío = texto predeterminado |

La pantalla valida mientras se eligen los colores (`POST /identidad/validar`) y muestra los errores y recomendaciones con el contraste calculado. Si una identidad guardada se edita a mano y deja de ser válida, el render usa la predeterminada (`PropsIdentidad.Crear`).

**Por qué las reglas de afirmaciones aplican también al usuario**: los textos del llamado aparecen en todos los anuncios, con cualquier producto. Una frase como «envío gratis» o «últimas piezas» sería una promesa general que el sistema no puede respaldar con datos.

## Tipografías

| Id | Llamativa (explosivo, divertido) | Sobria (cinemático, premium) | Lectura |
|---|---|---|---|
| `jugueton` (original) | Luckiest Guy | Baloo 2 | Baloo 2 |
| `redondeada` | Fredoka | Fredoka | Fredoka |
| `impacto` | Bebas Neue | Bebas Neue | Montserrat |
| `moderna` | Montserrat | Montserrat | Montserrat |
| `elegante` | Playfair Display | Playfair Display | Montserrat |

El perfil decide el tratamiento (mayúsculas, espaciado, sombra) y la tipografía decide la fuente. Para que el texto nunca se salga del encuadre, el tamaño se calcula con el **ancho real de cada fuente**, medido en Chromium con un texto en español, más un margen de 1.2. Por ejemplo, Bebas Neue mide 0.34 del tamaño de letra por carácter y Montserrat 0.64. Las medidas están en el catálogo (`FuenteCatalogo.AnchoMayus` / `AnchoMixto`).

## Contrato con Remotion

`IdentidadVisual` (`video-promos/src/anuncio/tipos.ts`) agrega `tipografia`, `estiloCierre` y `logoEnEscenas`. Las tipografías, paletas y estilos de cierre forman parte del catálogo generado (`catalogo.ts`). La prueba de contrato C# ↔ TypeScript los cubre, y TypeScript rechaza ids inexistentes al compilar.

## Endpoints

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/videos/identidad/catalogo` | Tipografías, paletas, estilos de cierre, límites e identidad predeterminada |
| GET | `/api/videos/identidad` | Identidad guardada (o la predeterminada) y recomendaciones |
| POST | `/api/videos/identidad/validar` | Valida sin guardar |
| PUT | `/api/videos/identidad` | Valida y guarda; 400 con la lista de errores |

`GET /api/videos/estado` incluye la identidad en `configuracion.identidad`. El `PUT /configuracion` existente no la modifica.

## Motor creativo

El texto del llamado lo define el negocio:
- Las propuestas por reglas usan los textos de la identidad.
- En las propuestas de Claude, el motor reemplaza `cta.texto` por el texto configurado para el canal y, si hay segundo renglón, también `cta.textoSecundario`.

## Dependencias agregadas

| Paquete | Versión | Tamaño | Licencia | Justificación |
|---|---|---|---|---|
| `@fontsource/bebas-neue` | 6.0.0 | 100 KB | OFL 1.1 | Tipografía «Impacto» |
| `@fontsource/montserrat` | 6.0.1 | 2.5 MB | OFL 1.1 | Lectura de «Impacto» y «Elegante»; tipografía «Moderna» |
| `@fontsource/fredoka` | 6.0.0 | 324 KB | OFL 1.1 | Tipografía «Redondeada» |
| `@fontsource/playfair-display` | 6.0.1 | 1.2 MB | OFL 1.1 | Tipografía «Elegante» |

Sin fuentes adicionales, la opción de tipografía no tendría a qué cambiar: solo existían Luckiest Guy y Baloo 2. Se usa el mismo mecanismo que ya tenía el proyecto: paquetes `@fontsource`, empaquetados con el render y sin internet. El render solo carga los pesos usados. No hay dependencias nuevas en .NET.

## Archivos

| Archivo | Cambio |
|---|---|
| `Servicios/Videos/Identidad/IdentidadVisual.cs` | Modelo, textos predeterminados, `ValidadorIdentidad` (contraste WCAG) |
| `Servicios/Videos/Identidad/PropsIdentidad.cs` | Identidad para las props de Remotion (la usará el render en la Fase 7) |
| `Servicios/Videos/Storyboard/CatalogoCreativo.cs` | Tipografías (con fuentes medidas), paletas, estilos de cierre |
| `Servicios/Videos/Storyboard/ValidadorStoryboard.cs` | `RevisarTextoLibre` (reglas de texto sin datos de producto) |
| `Servicios/Videos/ModelosVideo.cs` | `ConfiguracionVideo.Identidad` |
| `Endpoints/IdentidadApi.cs`, `Endpoints/VideosApi.cs` | Endpoints de identidad |
| `Servicios/Videos/Creativo/*`, `Endpoints/CreativoApi.cs` | Llamado a la acción desde la identidad |
| `wwwroot/js/videos.js`, `wwwroot/css/videos.css` | Tarjeta «4. Identidad visual de los anuncios» |
| `video-promos/src/anuncio/fuentes.ts` | Fuentes del catálogo y carga |
| `video-promos/src/anuncio/estilo.ts`, `TextoAnimado.tsx`, `AnuncioVideo.tsx`, `tipos.ts`, `escenas/*` | Fuentes desde la identidad; 3 estilos de cierre; logo en esquina |
| `video-promos/src/storyboard/catalogo.ts`, `tipos.ts` | Catálogo regenerado; tipos `TipografiaId`, `PaletaId`, `EstiloCierreId` |
| `video-promos/package.json`, `package-lock.json` | 4 fuentes |

## Pruebas de la Fase 5

- **`IdentidadTests`**:
  - predeterminada válida; las 5 paletas, válidas y sin recomendaciones;
  - contraste contra valores de referencia de WCAG (21:1, 1:1 y el gris #767676, 4.54:1);
  - colores con formato inválido o con poco contraste; catálogos cerrados;
  - 5 textos de llamado prohibidos; textos vacíos y longitud máxima;
  - una identidad guardada inválida usa la predeterminada; el logo en escenas requiere logotipo;
  - las fuentes medidas; el generador por reglas usa los textos de la identidad.
- **`MotorCreativoTests`**: con Claude simulado, el texto del llamado sale de la identidad.
- **`IdentidadApiTests`** (integración): catálogo, valores predeterminados, validar, 3 casos inválidos (400), guardado, y que `PUT /configuracion` no borra la identidad.
- **Renders** (scratch, 1080×1920, 30 FPS, H.264 + AAC):
  - explosivo + Impacto + Caramelo + Tarjeta + logo en escenas;
  - premium carrusel + Elegante + Negro y oro + Minimalista;
  - divertido + Redondeada + Claro + Logo y contactos.

  Se revisaron cuadro por cuadro: fuentes cargadas, textos dentro del encuadre, contraste del tema claro y cierres.
- **Pantalla** (Playwright, escritorio y celular): paleta, validación en vivo (afirmación y contraste), guardado y recarga, sin errores de JavaScript.

---

# Fase 6 · Editor y vista previa sin render

## Qué hace

Nueva pestaña **Videos promocionales › Anuncio publicitario**. La pestaña **Video carrusel** queda igual que antes.

1. **Qué anunciar**: de 1 a 5 juguetes aptos (con foto, precio y piezas), perfil creativo, duración aproximada y formato.
2. **Elegir propuesta**: el motor creativo (Fase 4) genera 3. Cada una muestra el gancho, las escenas, la duración y la música.
3. **Editar y revisar**, con la vista previa al lado:
   - Por escena: texto principal y secundario, duración, foto (de las fotos reales del juguete), animación del texto, entrada, salida, cámara, transición, efectos (hasta 2) y sonidos (hasta 2).
   - Del anuncio: música (pista incluida, música propia o ninguna), volumen y llamado a la acción (canal y textos).
   - «Ver esta escena» lleva el reproductor a esa escena.
   - «Regenerar escena» rehace solo esa escena. Admite una indicación opcional («más divertido»).

Todas las opciones salen del catálogo cerrado (`/api/videos/storyboard/catalogo`): no se puede elegir algo que Remotion no sepa dibujar.

## Cómo funciona la vista previa (sin render)

```
editor (videos-anuncio.js) ──cambio──► POST /api/videos/anuncios/vista  (350 ms después de la última tecla)
                                         ├─ ValidadorStoryboard con datos reales de la BD (Fase 2)
                                         └─ ArmadorAnuncio: precio, precio de comparación, fotos, identidad, audio
                           ◄── { valido, errores, avisos, props }
valido → PCReproductor.actualizar(props)   (@remotion/player con la composición «Anuncio»)
inválido → errores marcados en la escena; el reproductor conserva la última versión válida
```

- **Mismo dibujo que el MP4.** El reproductor importa `AnuncioVideo` de `video-promos/src/anuncio`, el mismo componente que se renderiza.
- **Precio y fotos.** Salen siempre de la BD en el servidor, nunca del navegador ni del storyboard. El precio de comparación usa la misma regla que el video carrusel (`ArmadorAnuncio.PrecioComparacion`, que ahora usa también `/generar`).
- **Lo que no se puede editar** (ids de producto, escenas obligatorias, orden): el validador lo rechaza aunque se envíe a mano.
- **Borrador.** Se guarda en el navegador (`localStorage`): juguetes, perfil, duración, formato y storyboard. Sobrevive a recargar la página. No toca la BD.
- **Al salir** de la pestaña o de Videos, el reproductor se desmonta y deja de sonar.

## Paquete del reproductor

| Archivo | Función |
|---|---|
| `video-promos/reproductor/reproductor.tsx` | Expone `window.PCReproductor.montar(el, props, {staticBase})`, que devuelve `actualizar`, `irA`, `segundoActual`, `duracionSeg` y `destruir` |
| `video-promos/reproductor/react-dom-client.d.ts` | Tipo mínimo de `react-dom/client`, para no agregar `@types/react-dom` |
| `video-promos/scripts/construir-reproductor.mjs` | Empaqueta con esbuild en `dist/reproductor/` (JS 755 KB minificado, CSS 10 KB, fuentes woff/woff2) |

- **Construcción.** Se hace en `npm install` (postinstall, después del audio) o con `npm run reproductor`. `dist/` no se versiona.
- **Sin el paquete construido**, la pestaña lo indica («ejecuta npm install en video-promos») y lo demás sigue funcionando.
- **Rutas de audio.** `staticFile()` de Remotion se resuelve con `window.remotion_staticBase = /api/videos/editor/public`, así la música y los efectos incluidos llegan desde `video-promos/public`.

## Endpoints (requieren sesión, como el resto de `/api/videos`)

| Método y ruta | Uso |
|---|---|
| `POST /api/videos/anuncios/vista` | `{productos, storyboard, formato}` → `{valido, errores, avisos, storyboard, props}`. Solo lectura |
| `GET /api/videos/editor/estado` | `{listo, version, mensaje}`: si el reproductor está construido |
| `GET /api/videos/editor/archivo/{ruta}` | Archivos de `video-promos/dist/reproductor` |
| `GET /api/videos/editor/public/{ruta}` | Archivos de `video-promos/public` (audio) |
| `GET /api/videos/musica` | Música propia cargada, para la vista previa (admite rangos) |

**Seguridad de los archivos.** `AnuncioApi.Archivo` solo entrega archivos que existen dentro de la carpeta base. Rechaza `..`, rutas absolutas y rutas codificadas (`%2e%2e`, `%2F`). Probado en `AnuncioApiTests`.

## Corrección incluida

Al subir música o logo dos veces en el mismo segundo, el archivo nuevo tenía el mismo nombre que el anterior y se borraba a sí mismo. Ahora no se borra si el nombre coincide (`VideosApi.Subir`). Lo cubre la prueba `Musica_PropiaSeSirveParaLaVistaPreviaYSobreviveASubidasSeguidas`.

## Dependencias declaradas

Ninguna se descarga de nuevo: ya estaban instaladas como dependencias internas de Remotion. Ahora se declaran porque el código las usa directamente.

| Paquete | Versión | Antes llegaba por | Uso |
|---|---|---|---|
| `@remotion/player` | 4.0.549 | `@remotion/cli`, `@remotion/studio` | Reproductor en el navegador |
| `esbuild` | 0.28.1 | `@remotion/bundler` | Empaquetar el reproductor |

`package-lock.json`: solo cambian las 2 líneas de dependencias raíz. `npm ci --dry-run` sin cambios de árbol. En la aplicación web (C#) no se agregó nada.

## Archivos

- **Nuevos:**
  - `Endpoints/AnuncioApi.cs`;
  - `Servicios/Videos/Anuncio/ArmadorAnuncio.cs` (props del Anuncio, reutilizable en la Fase 7 con URLs temporales);
  - `wwwroot/js/videos-anuncio.js`;
  - `video-promos/reproductor/*`, `video-promos/scripts/construir-reproductor.mjs`;
  - `tests/.../Integracion/AnuncioApiTests.cs`.
- **Modificados:**
  - `VideosApi.cs` (registro de `MapAnuncio`, regla de precio compartida, corrección de `Subir`);
  - `ContextoStoryboard.cs` (sobrecarga con productos ya consultados);
  - `index.html` (pestañas y script);
  - `videos.js` (pestañas; entrega productos y configuración al editor);
  - `app.js` (detiene el reproductor al salir de Videos);
  - `videos.css`;
  - `video-promos/{package.json, package-lock.json, tsconfig.json, .gitignore, README.md}`.

## Pruebas de la Fase 6

- **`dotnet test`: 163/163.** Nuevas:
  - vista con datos reales (precio, comparación de tiendas, fotos, zonas del formato, identidad);
  - texto inválido → error en la escena y sin props;
  - formato o storyboard faltante → 400;
  - juguete eliminado → ya no es apto;
  - archivos del reproductor y del audio, con intentos de salir de la carpeta → 404;
  - música propia servida y sobreviviendo a dos subidas seguidas;
  - estado del editor sin construir.
- **`npx tsc --noEmit`** (incluye `reproductor/`) y construcción con esbuild: correctos.
- **Navegador (Playwright) con la app real y el paquete construido**, sin errores de JavaScript ni respuestas fallidas:
  - elegir 2 juguetes y generar 3 propuestas;
  - editar el texto de una escena: el reproductor cambia sin render;
  - escribir «Envío gratis hoy»: error en la escena 2; al corregirlo, desaparece;
  - cambiar animación y música;
  - regenerar el gancho;
  - recargar: el borrador se conserva;
  - salir de la pestaña: el reproductor se desmonta;
  - vista móvil (390 px);
  - música propia y efectos servidos con rangos (206).


# Fase 7 · Calidad, validaciones y exportación MP4

## Qué hace

En el editor de anuncios se agrega la tarjeta **4. Calidad y exportación**:

- **Lista de revisión** con 7 puntos (verde, aviso o error). Se actualiza con cada edición.
- **Vista previa en video (media resolución)**: MP4 de 540 × 960 para revisar rápido. No se guarda en el historial.
- **Exportar MP4**: 1080 × 1920, 30 FPS, H.264 y audio AAC. Se guarda en el historial con su título.
- Los dos botones solo se habilitan si el anuncio es válido y no hay errores (rojo). Los avisos (amarillo) no bloquean.
- Al terminar se muestra el video, el botón de descarga y el resultado de la **verificación del archivo**.

## Los 7 puntos de la revisión (antes de renderizar)

| Requisito | Cómo se cumple | Qué se revisa (`ValidadorCalidad.Revisar`) |
|---|---|---|
| Fotografías originales | El render recibe el archivo original de `datos/imagenes` por URL temporal; no se recorta, comprime ni filtra | Que exista y sea imagen. Aviso si el lado mayor es menor a 800 px o la foto es muy alargada (más de 3:1). Error si falta |
| Proporciones y colores reales | `objectFit: contain` en todas las escenas y cámaras; sin filtros de color sobre la foto | Medido en un video de prueba (abajo) |
| Textos legibles | Contraste WCAG ≥ 4.5:1 (Fase 5) y **tamaño mínimo de 48 px** en el video (60 px recomendado), máximo 3 renglones | Contraste en el servidor. El tamaño se calcula en `video-promos/src/anuncio/calidad.ts` con **el mismo cálculo** con el que se dibuja (`medidas.ts`); el editor lo consulta en el navegador y el render se detiene si un texto no cabe |
| Sincronización audiovisual | Música y efectos se colocan por cuadro; `enforceAudioTrack` garantiza pista de audio aunque esté en silencio | Música con volumen 0, sin audio o música propia faltante: aviso. En el archivo terminado: inicio y duración de audio y video |
| Sin cortes abruptos | Como máximo **2 cortes secos** por anuncio y **nunca** hacia el cierre de marca | El validador del storyboard lo rechaza (nueva regla), el motor por reglas ya no los genera y a Claude se le indica en las reglas. La revisión agrega aviso si el perfil es cinemático o premium y hay cortes |
| Identidad visual consistente | Los mismos colores, tipografía y cierre en todas las escenas (Fase 5) | Identidad válida; logo configurado que ya no existe: aviso |
| Llamado a la acción e identidad al final | Penúltima escena: llamado; última: cierre de marca | Error si no termina en cierre; aviso si el llamado no va justo antes o si no hay nombre, logo ni contactos |
| Formato de exportación | `render.mjs`: H.264, yuv420p, BT.709, AAC, 30 FPS, 1080 × 1920 | Se comprueba en el archivo terminado (siguiente sección) |

## Verificación del archivo terminado

Después de renderizar, `render.mjs` mide el MP4 con `ffprobe` (incluido en `@remotion/cli`, sin descargas) y escribe
`VERIFICACION {json}`. `ValidadorCalidad.VerificarArchivo` compara:

- resolución (1080 × 1920, o 540 × 960 en la vista previa), 30 FPS, códec `h264`, `yuv420p`, `bt709`;
- duración contra la del storyboard (tolerancia 0.1 s + 1 cuadro);
- audio `aac`, que empiece junto con el video y dure lo mismo (tolerancia 0.1 s).

**Si algo no cumple, el archivo se borra y el trabajo queda en error** con el motivo; no se entrega un MP4 fuera de
especificación. Si `ffprobe` no se pudiera ejecutar, el video se entrega con un aviso («no se pudo medir»).
El resultado queda en el historial (`RegistroVideo.Calidad`) y se muestra como «Verificado».

## Medición de proporciones y colores (video de prueba)

Imagen de control de 1200 × 800 (círculo rojo de 600 px, cuadros azul y verde) exportada con cámara estática, parallax y paneo.
Se midieron cuadros del MP4 final dentro del marco de la foto:

| Momento | Cámara | Proporción de la foto (original 1.500) | Círculo (original 1.000) | ΔE rojo / azul / verde |
|---|---|---|---|---|
| 2.5 s | estática | 1.495 | 1.000 | 0.9 / 0.2 / 0.9 |
| 4.0 s | estática | 1.495 | 0.998 | 0.9 / 0.5 / 0.9 |
| 6.0 s | parallax | 1.504 | 1.005 | 0.9 / 1.0 / 0.9 |
| 7.5 s | parallax | 1.500 | 1.005 | 0.9 / 1.2 / 0.9 |
| 10.0 s | paneo horizontal | 1.506 | 1.000 | 0.9 / 0.5 / 0.9 |
| 11.5 s | paneo horizontal | 1.504 | 1.005 | 0.9 / 0.5 / 0.9 |

- **Proporciones:** la desviación máxima es 0.6 % (redondeo de píxeles y la ligera perspectiva del parallax).
- **Colores:** ΔE (CIE76) ≤ 1.2 en todos los casos. Un ΔE menor a 2 no se distingue a simple vista.
- **Limitación:** el fondo de las escenas es la misma foto desenfocada y con más saturación (decorativo). La foto del producto, al frente, no lleva filtros.

## Textos: una sola medida para dibujar y validar

`video-promos/src/anuncio/medidas.ts` concentra el ancho, el tamaño máximo y los caracteres por renglón de cada tipo de
escena. Las 6 escenas y `calidad.ts` usan esas mismas funciones, así que la validación y el dibujo no pueden diferir.
Ejemplo medido: «Superextraordinariamenteincreíb» en el gancho queda en 34 px con la tipografía Moderna (error) y en
tamaño válido con Impacto, que es más angosta.

## Endpoints

| Método y ruta | Uso |
|---|---|
| `POST /api/videos/anuncios/vista` | Ahora también devuelve `calidad: {apto, revisiones[]}` |
| `POST /api/videos/anuncios/generar` | `{productos, storyboard, formato, vistaPrevia}` → 202 `{id, calidad}`. 400 si no es válido o no es apto (con `errores` y `calidad`). 503 si falta Node o `npm install` |
| `GET /api/videos/trabajos/{id}` y `/historial` | Incluyen `titulo` y `calidad` (con la revisión `archivo`) |

El render del anuncio usa la misma cola, URLs temporales (`/videos-medios/{token}/…`), cancelación y bitácora que el video carrusel.

## Configuración nueva (opcional)

`REMOTION_BROWSER`: ruta a un Chrome Headless Shell ya instalado. Sirve cuando la computadora no puede descargarlo con
`npx remotion browser ensure`. Sin la variable, todo funciona igual que antes.

## Dependencias

**Ninguna nueva.** Se usa el `ffprobe` que ya trae `@remotion/cli`. Las dimensiones de las fotos se leen de la cabecera
del archivo con código propio (`InspectorImagen`, JPG, PNG, GIF y WEBP), sin librerías de imagen.

## Archivos

- **Nuevos:**
  - `Servicios/Videos/Calidad/ValidadorCalidad.cs`;
  - `Servicios/Videos/Calidad/InspectorImagen.cs`;
  - `video-promos/src/anuncio/medidas.ts`;
  - `video-promos/src/anuncio/calidad.ts`;
  - `tests/.../Unitarias/CalidadTests.cs`;
  - `tests/.../Integracion/ExportacionTests.cs`.
- **Modificados:**
  - `AnuncioApi.cs` (calidad en la vista, `POST /anuncios/generar`);
  - `RenderizadorVideos.cs` (props genéricas, lectura de `VERIFICACION`, rechazo de archivos fuera de especificación, motivo del error más claro);
  - `ModelosVideo.cs` (`Modalidades.Anuncio`, `RegistroVideo.Titulo` y `Calidad`);
  - `VideosApi.cs` (historial con título y calidad);
  - `CatalogoCreativo.cs`, `ValidadorStoryboard.cs`, `GeneradorPorReglas.cs`, `MotorCreativo.cs` (regla de cortes secos);
  - `video-promos/scripts/render.mjs` (verificación, `enforceAudioTrack`, `REMOTION_BROWSER`);
  - `video-promos/src/Root.tsx` (el render se detiene si un texto es ilegible);
  - `TextoAnimado.tsx` y las 6 escenas (usan `medidas.ts`);
  - `reproductor.tsx` (expone `revisarTextos`);
  - `catalogo.ts` (copia del catálogo);
  - `videos-anuncio.js`, `videos.js`, `app.js`, `videos.css`;
  - 3 archivos de pruebas existentes: sus storyboards de ejemplo tenían todas las transiciones en «corte», que ahora no se permite.

## Pruebas de la Fase 7

- **`dotnet test`: 185/185** (22 nuevas):
  - lectura de dimensiones PNG, JPG (normal y progresivo), GIF y WEBP (VP8 y VP8X), y archivos que no son imagen;
  - revisión de fotos (resolución media, muy pequeña, alargada, faltante, no imagen), cortes, cierre, audio, logo y contraste;
  - verificación del MP4 correcta (final y vista previa) y 8 casos fuera de especificación (FPS, códec, color, audio, sincronía y duración);
  - el motor por reglas, en los 4 perfiles, 2 tipos de anuncio y 6 variantes, nunca pasa de 2 cortes ni corta hacia el cierre, también al regenerar escenas;
  - de punta a punta con un generador simulado: exportar, verificar, historial con título y calidad, vista previa a media resolución, archivo fuera de especificación borrado y no entregado, anuncio inválido (400) y sin dependencias (503).
- **`npx tsc --noEmit`** y construcción del reproductor: correctos.
- **Render real con Remotion** (app en ejecución, Chrome Headless Shell local):
  - anuncio cinemático de 2 juguetes: 13.87 s, verificado (diferencia audio/video 0.000 s);
  - imagen de control: 15.07 s, verificado; mediciones de la tabla anterior;
  - texto ilegible forzado: el render se detiene con «El texto quedaría de 34 px…».
- **Navegador (Playwright)**, sin errores de JavaScript:
  - las 7 revisiones en verde;
  - un texto demasiado largo marca la escena y bloquea «Exportar MP4»; al corregirlo se habilita;
  - exportar: video, descarga y «Archivo verificado 1080×1920, 30 FPS, H.264 yuv420p, BT709, audio AAC 48 kHz»;
  - vista previa en video: 540 × 960 verificada;
  - el historial muestra «Anuncio publicitario · …» con la marca «Verificado».

# Fase 8 · Implementación: cierre de pendientes y entrega

La Fase 8 pide implementar en orden: diagnóstico, arquitectura, catálogo de escenas, motor creativo, composición
audiovisual, previsualización, renderizado, exportación y pruebas. Los pasos 1 a 8 se entregaron en las Fases 1 a 7.
En esta fase se revisaron los 12 problemas del diagnóstico (doc 06) contra el código. Quedaban abiertos tres, que ya se cerraron:

| Problema del diagnóstico | Estado antes | Qué se hizo |
|---|---|---|
| P8 · Audio sin sincronía con el ritmo | El catálogo guardaba el tempo de cada pista, pero ningún código lo usaba | **Rejilla rítmica** (`RitmoMusical`) |
| P11 · Sin pruebas del lado de Remotion | Solo revisión de tipos | **Prueba de humo** con render real (`npm run prueba`) |
| P12 · Consulta N+1 de existencias | 4 consultas por juguete cada vez que el editor revisa el anuncio | **2 consultas en total** (`Ventas.DisponibleVentaPorProductoAsync`) |

## Rejilla rítmica

`Servicios/Videos/Anuncio/RitmoMusical.cs`, aplicada en `ArmadorAnuncio`. Así la usan por igual la vista previa y el MP4.

- Ajusta la duración de cada escena unos cuadros para que **cada cambio de escena y el final del anuncio caigan en un tiempo** de la música.
- El cambio de escena es el inicio de la transición, donde suena el «whoosh».
- Elige el tiempo más cercano (como máximo medio tiempo: 0.23 s a 128 BPM). Si ese no cabe en la duración mínima o máxima de la escena, elige el siguiente (como máximo un tiempo).
- Respeta todas las reglas del validador (duraciones por tipo, transiciones, duración total). El resultado se vuelve a validar en las pruebas.
- **El storyboard del usuario no cambia:** el editor sigue mostrando lo que escribió y el ajuste solo se aplica al dibujar. «Ver esta escena» usa los tiempos ajustados.
- Solo con las pistas incluidas, cuyo tempo se conoce y cuyo primer tiempo está en el segundo 0 (las genera `generar-audio.mjs`). Con música propia o sin música no se ajusta nada, y la revisión de calidad lo indica.
- La revisión «Sincronización audiovisual» informa cuántos puntos quedaron en el pulso, por ejemplo «128 BPM: 6 de 6».

**Medición en un MP4 real** (perfil explosivo, pista enérgica de 128 BPM, 14.53 s):

| Medida | Resultado |
|---|---|
| Golpes de bombo detectados en el audio del MP4 | 61; mediana de desfase contra la rejilla de 128 BPM desde 0 s: 2.5 ms (algunos picos son efectos de sonido, no bombo) |
| Distancia de cada cambio de escena al golpe de bombo medido más cercano | 10.0, 6.7, 6.7, 16.7 y 6.7 ms (un cuadro de video dura 33.3 ms) |
| Final del anuncio | 14.533 s = 31.00 tiempos |
| Corte seco del gancho medido en la imagen | cuadro 42 = 1.400 s, igual que las props |

En las propuestas del motor por reglas (4 perfiles × 2 tipos × 3 duraciones × 3 variantes = 72 anuncios, 540 puntos),
el 100 % de los puntos queda en el pulso y todos los anuncios ajustados siguen siendo válidos.

## Existencias en una sola consulta

**Antes:** `CatalogoVideo` llamaba a `Ventas.DisponibleVentaAsync` por cada juguete: 4 consultas por juguete (lotes, detalles de venta, ventas y pallets). El editor consulta el catálogo con cada edición.

**Ahora:** `Ventas.DisponibleVentaPorProductoAsync` hace 2 consultas para todos los juguetes:
- las piezas vendidas por lote, agrupadas en la base de datos y sin contar ventas canceladas;
- los lotes vendibles.

La regla es la misma que la de venta: se suman las piezas de los lotes vendibles menos las vendidas, sin negativos. Si el contexto tuviera cambios sin guardar, se usa la regla anterior, juguete por juguete. La prueba `Existencias_EnUnaConsulta_IgualesALaReglaDeVenta` compara las dos reglas en 5 casos: sin movimientos, venta entregada, devolución dañada a un lote no vendible, cancelación y apartado.

## Prueba de humo de Remotion

`video-promos/scripts/prueba-humo.mjs` (`npm run prueba`, alrededor de 1 minuto). No necesita la aplicación, la base de datos ni internet:

1. Genera una foto de control (PNG de 1200 × 800 creado en el propio script) y renderiza con `render.mjs` un anuncio de 5 escenas a media resolución.
2. Comprueba 540 × 960, 30 FPS, H.264 yuv420p, BT.709, duración, audio AAC y sincronía.
3. Repite con un texto ilegible: el render debe negarse con el motivo.

Resultado en este equipo: las 9 comprobaciones correctas. Diferencia entre audio y video: 0.001 s.

## Dependencias

**Ninguna nueva.** El PNG de control se genera con `zlib` de Node y la medición usa el `ffprobe` de `@remotion/cli`.

## Archivos de la Fase 8

- **Nuevos:**
  - `Servicios/Videos/Anuncio/RitmoMusical.cs`;
  - `video-promos/scripts/prueba-humo.mjs`;
  - `tests/.../Unitarias/RitmoMusicalTests.cs`;
  - `tests/.../Integracion/Fase8Tests.cs`;
  - `docs/08-videos-entrega.md`;
  - `docs/img/videos-antes-despues.jpg`.
- **Modificados:**
  - `ArmadorAnuncio.cs` (aplica el ritmo);
  - `AnuncioApi.cs` (duración registrada ya ajustada);
  - `ValidadorCalidad.cs` (informa el ritmo);
  - `Ventas.cs` y `CatalogoVideo.cs` (existencias en una consulta);
  - `videos-anuncio.js` («Ver esta escena» con los tiempos dibujados);
  - `video-promos/package.json` (script `prueba`).

## Pruebas de la Fase 8

- **`dotnet test`: 189/189** (4 nuevas: 3 de ritmo y 1 de existencias).
- **`npm run prueba`**: correcta (render real y rechazo del texto ilegible).
- **Render real desde la aplicación**: anuncio explosivo con la pista de 128 BPM, verificado (1080 × 1920, diferencia de audio 0.016 s) y medido (tabla anterior).
