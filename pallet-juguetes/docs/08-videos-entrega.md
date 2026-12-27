# Videos promocionales · Entrega del proyecto «Evolución del módulo de generación de videos»

Fecha: 2026-12-27 · Rama `claude/awesome-goldberg-27wexs` · Base del proyecto: commit `f25ffd6` (video carrusel).

## 1. Resumen ejecutivo

- **Antes:** el módulo generaba un carrusel con la misma plantilla para cada juguete: foto, nombre y precio.
- **Ahora**, además, genera **anuncios comerciales**:
  - gancho inicial, exhibición, detalle, revelado de precio, llamado a la acción y cierre de marca;
  - 4 estilos creativos (explosivo, cinemático, divertido y premium);
  - 3 propuestas por solicitud, editables escena por escena con vista previa inmediata;
  - exportación MP4 verificada automáticamente.
- **El carrusel original sigue funcionando** en su propia pestaña.
- **Datos reales:** precios y fotos salen siempre de la base de datos; ningún texto generado puede cambiarlos ni inventar ofertas.
- **Sin inteligencia artificial:** funciona con reglas. Con una clave de Claude, las propuestas las redacta el modelo, siempre dentro de un catálogo cerrado.
- **Pruebas:** 189 automatizadas (105 antes del proyecto), más una prueba de humo de render real.

**Criterio de éxito («que dejen de parecer presentaciones de fotografías»).** Cuadros reales de dos videos generados con los mismos datos de prueba:

![Antes (arriba): video carrusel. Después (abajo): anuncio con perfil cinemático](img/videos-antes-despues.jpg)

- **Arriba, el carrusel:** la misma composición en cada juguete.
- **Abajo, el anuncio:** gancho, exhibición, precio, segundo juguete, precio y cierre con contactos. Cada escena tiene composición, cámara, tipografía y transición propias, y los cambios de escena caen en el pulso de la música.
- **Las imágenes son de prueba** (figuras de colores), no fotografías del catálogo. Conviene repetir la comparación con juguetes reales antes de presentarla.

## 2. Entrega por fase

| Fase | Resultado | Commit |
|---|---|---|
| 1 · Diagnóstico | 12 problemas identificados (P1–P12) y arquitectura objetivo | `c0b230f` |
| 2 · Arquitectura y storyboard | Storyboard JSON con catálogo cerrado, esquema y validador con datos reales | `00d4cd8` |
| 3 · Catálogo de escenas y composición audiovisual | 6 escenas, 12 efectos, 6 cámaras, 7 transiciones, 4 pistas y 7 efectos de sonido propios | `d79c810` |
| 4 · Motor creativo | 3 propuestas con Claude (salida estructurada) o por reglas; regenerar una escena | `e98b718` |
| 5 · Identidad visual | Colores con revisión de contraste, 5 tipografías, 3 cierres, logo y textos del llamado | `d672a14` |
| 6 · Previsualización | Editor con vista previa en el navegador, sin render | `871416c` |
| 7 · Calidad, renderizado y exportación | 7 revisiones, MP4 1080 × 1920 30 FPS H.264/AAC y verificación del archivo terminado | `005d5b3` |
| 8 · Implementación y pruebas | Ritmo musical, existencias en una consulta, prueba de humo de Remotion y esta entrega | (este commit) |

Los 12 problemas del diagnóstico quedaron atendidos. P9 («un solo diseño para los 5 formatos») no era un defecto: cada formato conserva su zona segura.

## 3. Cómo funciona

```
Juguetes (BD) ─► Motor creativo (Claude o reglas) ─► Storyboard JSON ─► Validador (catálogo cerrado + datos reales)
                                                                          │
           Editor en el navegador ◄── props (precio y fotos de la BD, identidad, ritmo) ──┤
           (misma composición, sin render)                                                 │
                                                                                           ▼
                        Revisión de calidad (7 puntos) ─► Render (Remotion) ─► Verificación del MP4 ─► Historial y descarga
```

El detalle técnico de cada fase está en `docs/07-videos-arquitectura.md`. El diagnóstico inicial, en `docs/06-videos-diagnostico.md`.

## 4. Archivos modificados

Desde la base `f25ffd6`: **81 archivos** (58 nuevos, 23 modificados). Lista completa: `git diff --name-status f25ffd6`.

| Área | Nuevos | Modificados |
|---|---|---|
| Backend C# (`src/PalletControl`) | Endpoints `AnuncioApi`, `CreativoApi`, `IdentidadApi`, `StoryboardApi`; servicios `Videos/Storyboard/*` (5), `Videos/Creativo/*` (4), `Videos/Identidad/*` (2), `Videos/Anuncio/*` (2), `Videos/Calidad/*` (2) | `VideosApi.cs`, `Program.cs`, `PalletControl.csproj`, `ModelosVideo.cs`, `RenderizadorVideos.cs`, `CatalogoVideo.cs`, `Ventas.cs` |
| Interfaz (`wwwroot`) | `js/videos-anuncio.js` | `index.html`, `js/app.js`, `js/videos.js`, `css/videos.css` |
| Remotion (`video-promos`) | `src/anuncio/*` (18), `src/storyboard/*` (2), `reproductor/*` (2), `scripts/construir-reproductor.mjs`, `scripts/prueba-humo.mjs` | `src/Root.tsx`, `src/escenas/Cierre.tsx`, `scripts/render.mjs`, `scripts/generar-audio.mjs`, `package.json`, `package-lock.json`, `tsconfig.json`, `.gitignore`, `README.md` |
| Pruebas | 5 unitarias (`StoryboardTests`, `MotorCreativoTests`, `IdentidadTests`, `CalidadTests`, `RitmoMusicalTests`) y 5 de integración (`StoryboardApiTests`, `IdentidadApiTests`, `AnuncioApiTests`, `ExportacionTests`, `Fase8Tests`) | `AppFactory.cs` |
| Documentación | `docs/06`, `docs/07`, `docs/08`, `docs/img/videos-antes-despues.jpg` | `README.md`, `docs/bitacora-cambios.md` |

**Esquema de la base de datos: sin cambios.** La configuración, la identidad y el historial de videos se guardan en
`datos/videos/` (JSON), con campos nuevos opcionales y compatibles con lo anterior.

## 5. Dependencias incorporadas

| Dependencia | Versión | Fase | Justificación |
|---|---|---|---|
| NuGet `Anthropic` | 13.25.0 | 4 | SDK oficial para llamar a Claude con salida estructurada, reintentos y respaldo ante rechazos. Opcional en tiempo de ejecución: sin credenciales no se usa |
| `@fontsource/bebas-neue`, `montserrat`, `fredoka`, `playfair-display` | 6.0.0 / 6.0.1 | 5 | Tipografías de la identidad visual, incluidas localmente (render sin internet). Licencia SIL OFL 1.1, uso comercial permitido |
| `@remotion/player` | 4.0.549 | 6 | Vista previa en el navegador. **Ya estaba instalado** como dependencia interna de Remotion; solo se declaró |
| `esbuild` | 0.28.1 | 6 | Empaquetar el reproductor. **Ya estaba instalado** (`@remotion/bundler`); solo se declaró |
| `@remotion/shapes` | — | 3 | **Retirada**: estaba declarada y no se usaba |

Las Fases 2, 3, 7 y 8 no agregaron dependencias. La medición de video usa el `ffprobe` que ya incluye `@remotion/cli`.
Las dimensiones de las fotos se leen de la cabecera con código propio.

## 6. Resultados de las pruebas

| Prueba | Resultado |
|---|---|
| `dotnet test` (unitarias e integración) | **189/189** (105 antes del proyecto; 84 nuevas) |
| `npx tsc --noEmit` (Remotion y reproductor) | Sin errores |
| `npm run prueba` (render real, sin la aplicación) | 9/9 comprobaciones: 540 × 960, 30 FPS, H.264 yuv420p, BT.709, AAC 48 kHz, audio y video con 0.001 s de diferencia; texto ilegible rechazado |
| Render real desde la aplicación (Fase 7) | Anuncio de 2 juguetes: 13.87 s, verificado, diferencia de audio 0.000 s |
| Proporciones y colores (imagen de control, Fase 7) | Proporción de la foto: desviación máxima 0.6 %. Color: ΔE ≤ 1.2 (imperceptible) |
| Ritmo (MP4 real, 128 BPM, Fase 8) | Cambios de escena a 6.7–16.7 ms del golpe de bombo medido (medio cuadro = 16.7 ms) |
| Navegador (Playwright, Fases 6 y 7) | Flujo completo sin errores de JavaScript: propuestas, edición, vista previa, bloqueo por texto ilegible, exportación y verificación |
| Video carrusel existente | Sigue generándose y ahora también se verifica: 540 × 960 a media resolución, diferencia de audio 0.003 s |

## 7. Operación

```powershell
cd video-promos
npm install                  # dependencias, audio incluido y reproductor del editor
npx remotion browser ensure  # Chrome Headless Shell para renderizar (~130 MB)
npm run prueba               # opcional: comprueba que el render funciona en este equipo
```

- **Claude (opcional):** `ant auth login` o la variable `ANTHROPIC_API_KEY`, o `dotnet user-secrets set "Videos:Claude:ApiKey" …`. La clave nunca va en el repositorio. Detalle en el doc 07, Fase 4.
- **`REMOTION_BROWSER` (opcional):** ruta a un Chrome Headless Shell ya instalado, si el equipo no puede descargarlo.
- **`REMOTION_GL=swangle`:** en equipos sin GPU utilizable.

## 8. Decisiones pendientes y limitaciones

1. **Licencia de Remotion.** Gratuita para personas y empresas de hasta 3 empleados; las empresas más grandes requieren licencia (remotion.dev/license). Pendiente de confirmar según el tamaño de la empresa. El proyecto no activa ninguna aceptación de licencia por su cuenta.
2. **Clave de Claude** (opcional). Implica internet y costo por uso. El modelo predeterminado requiere retención de datos de 30 días en la organización de Anthropic; con retención cero se configura otro modelo (doc 07, Fase 4).
3. **Limitaciones conocidas:**
   - Con música propia no se conoce el tempo, así que los cambios de escena no se ajustan al pulso.
   - El fondo de las escenas es la foto desenfocada (decorativo); la foto del producto, al frente, va sin filtros.
   - Las mediciones de esta entrega se hicieron con imágenes de prueba en un equipo Linux. Conviene repetir `npm run prueba` y un anuncio real en el equipo de producción.
