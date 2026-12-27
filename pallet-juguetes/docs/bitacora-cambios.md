# Bitácora de cambios

Formato: fecha · versión · cambios · impacto en datos.

## 2026-12-27 · Videos: ritmo musical, existencias en una consulta y entrega (Fase 8)

**Agregado**:
- Los cambios de escena y el final del anuncio caen en el pulso de la música (pistas incluidas). El storyboard del usuario no cambia; el ajuste solo se aplica al dibujar.
- Prueba de humo del generador: `npm run prueba` renderiza un anuncio real y comprueba el formato.
- Documento de entrega `docs/08-videos-entrega.md`.

**Mejorado**: el catálogo de videos calcula las existencias de todos los juguetes en 2 consultas, en lugar de 4 por juguete, con la misma regla de venta.

**Dependencias**: ninguna nueva. **Impacto en datos**: ninguno.

## 2026-12-27 · Videos: calidad, validaciones y exportación MP4 del anuncio (Fase 7)

**Agregado**:
- Tarjeta «4. Calidad y exportación» en el editor de anuncios: 7 revisiones (fotos originales, identidad, textos legibles, sin cortes abruptos, sincronización audiovisual, cierre con llamado e identidad, formato).
- Exportar el anuncio a MP4 1080 × 1920, 30 FPS, H.264 y AAC, y vista previa en video a media resolución.
- Verificación automática del archivo terminado. Si no cumple el formato, se borra y no se entrega.
- Tamaño mínimo de texto (48 px) medido con el mismo cálculo con el que se dibuja.
- El historial muestra el título del anuncio y la marca «Verificado».
- Endpoint `POST /api/videos/anuncios/generar`; `/anuncios/vista` devuelve la revisión de calidad.

**Cambiado**: como máximo 2 cortes secos por anuncio y ninguno hacia el cierre de marca (validador, motor por reglas e instrucciones a Claude).

**Corregido**: el error de un render mostraba la última línea técnica en lugar del motivo.

**Dependencias**: ninguna nueva. **Configuración opcional**: `REMOTION_BROWSER`.

**Impacto en datos**: el historial (`datos/videos/historial.json`) gana los campos opcionales `titulo` y `calidad`; los registros anteriores siguen funcionando. **Documentación**: `docs/07-videos-arquitectura.md` (sección Fase 7).

## 2026-12-27 · Videos: editor de anuncios con vista previa sin render (Fase 6)

**Agregado** (el video carrusel actual no cambia; queda en su propia pestaña):
- Pestaña «Anuncio publicitario»: elegir juguetes, perfil y formato, generar 3 propuestas, elegir una y editarla.
- Edición por escena (textos, duración, foto, animación, entrada, salida, cámara, transición, efectos, sonidos), música y llamado a la acción.
- Vista previa en el navegador con el reproductor de Remotion: las mismas escenas del video final, sin renderizar.
- Validación en el servidor con cada cambio. Los errores se marcan en la escena.
- Regenerar una escena, con indicación opcional.
- El borrador se guarda en el navegador.
- Endpoints `POST /api/videos/anuncios/vista`, `GET /api/videos/editor/{estado,archivo/*,public/*}`, `GET /api/videos/musica`.

**Corregido**: subir música o logo dos veces en el mismo segundo borraba el archivo recién subido.

**Dependencias**: `@remotion/player` y `esbuild` se declaran en `video-promos`. Ya estaban instaladas como dependencias internas de Remotion: no se descarga nada nuevo. `npm install` ahora también construye el reproductor.

**Impacto en datos**: ninguno. **Documentación**: `docs/07-videos-arquitectura.md` (sección Fase 6).

## 2026-12-27 · Videos: identidad visual configurable (Fase 5)

**Agregado** (el video carrusel actual no cambia):
- Identidad visual de los anuncios: 5 colores con revisión de contraste (WCAG), 5 paletas de partida, 5 tipografías, 3 estilos de cierre, logo opcional en la esquina y textos del llamado a la acción por canal.
- Tarjeta «4. Identidad visual de los anuncios» en Videos promocionales, con muestra de colores y validación mientras se edita.
- Endpoints `GET /api/videos/identidad/catalogo`, `GET|PUT /api/videos/identidad`, `POST /api/videos/identidad/validar`.
- El motor creativo toma el texto del llamado de la identidad.

**Dependencias**: 4 fuentes `@fontsource` con licencia OFL (Bebas Neue, Montserrat, Fredoka, Playfair Display).

**Impacto en datos**: `datos/videos/configuracion.json` gana el bloque `identidad`. Las configuraciones existentes siguen funcionando con los valores originales. **Documentación**: `docs/07-videos-arquitectura.md` (sección Fase 5).

## 2026-12-27 · Videos: motor creativo con Claude (Fase 4)

**Agregado** (el video actual no cambia):
- Motor creativo: 3 propuestas de storyboard por solicitud, con ganchos distintos y respetando el perfil (explosivo, cinemático, divertido o premium).
- Con Claude configurado, las propuestas se generan con salida estructurada sobre el catálogo cerrado. Sin Claude, o si falla, se generan por reglas.
- Todas las propuestas pasan por el validador. A Claude no se le envían precios ni URLs.
- Regenerar una sola escena, con o sin Claude.
- Endpoints `GET /api/videos/creativo/estado`, `POST /api/videos/creativo/propuestas`, `POST /api/videos/creativo/regenerar-escena`.

**Dependencia**: NuGet `Anthropic` 13.25.0 (SDK oficial; justificación en el doc 07).

**Configuración**: `Videos:Claude:*`. La clave nunca va en el repositorio.

**Impacto en datos**: ninguno. **Documentación**: `docs/07-videos-arquitectura.md` (sección Fase 4).

## 2026-12-27 · Videos: escenas, efectos y audio del anuncio (Fase 3)

**Agregado** (el video actual no cambia):
- Composición «Anuncio» en `video-promos/src/anuncio/` que dibuja un storyboard validado.
- 6 escenas (gancho, exhibición, detalle, revelado de precio, llamado a la acción, cierre de marca).
- 12 efectos, 6 movimientos de cámara, 6 entradas, 5 salidas, 5 animaciones de texto y 7 transiciones.
- Estilo propio para cada uno de los 4 perfiles. Colores tomados de la identidad, sin marca fija.
- Fotos a su proporción real, sin deformar ni recortar.
- Audio: 4 pistas (una por perfil) y 3 efectos de sonido nuevos, sintetizados en `generar-audio.mjs`. Los sonidos se sincronizan con las animaciones.

**Cambiado**: `@remotion/shapes` deja de declararse; no se usaba.

**Impacto en datos**: ninguno. **Documentación**: `docs/07-videos-arquitectura.md` (sección Fase 3).

## 2026-12-27 · Videos: contrato del storyboard de anuncios (Fase 2)

**Agregado** (base de la evolución a anuncios publicitarios; el video actual no cambia):
- Catálogo controlado (`Servicios/Videos/Storyboard/CatalogoCreativo.cs`): 6 tipos de escena, entradas, salidas, cámaras, transiciones, 12 efectos, animaciones de texto, música, sonidos, canales de llamado a la acción y 4 perfiles (explosivo, cinemático, divertido, premium).
- Storyboard JSON v1 y su validador: solo ids del catálogo, productos y fotos reales de la selección, textos sin precios ni afirmaciones que no estén en los datos del producto, narrativa (gancho → … → llamado → cierre) y tiempos recalculados.
- Esquema JSON generado desde el catálogo y endpoints `GET /api/videos/storyboard/catalogo`, `GET /api/videos/storyboard/esquema`, `POST /api/videos/storyboard/validar`.
- `/api/videos/productos` agrega `fotos` (id, url, principal); no se quitó ningún campo.
- Copia del catálogo y tipos para Remotion (`video-promos/src/storyboard/`), verificada por una prueba de contrato.

**Impacto en datos**: ninguno. **Documentación**: `docs/06-videos-diagnostico.md`, `docs/07-videos-arquitectura.md`.

## 2026-12-20 · Catálogo sin precios

**Agregado**: cuarta opción **Sin precios** en «Precio del catálogo». El PDF no muestra ningún precio: ni en las fotos de la portada ni en las fichas (el resto de la ficha queda igual: foto, categoría, nombre, descripción y condición). Con esta opción se pueden incluir todos los juguetes disponibles, aunque no tengan precio capturado.

**Impacto en datos**: ninguno en la BD. La opción se recuerda en `localStorage` (`pallet-catalogo-prefs.tipo = "ninguno"`).

**Archivos**: `wwwroot/js/catalogo.js`.

## 2026-12-20 · Catálogo: elegir el precio a mostrar

**Agregado**: en la ventana del catálogo, selector **Precio del catálogo** con tres opciones:
- **Al público**: tu precio objetivo o, si no tiene, el sugerido (lo que se usaba hasta ahora; sigue siendo la opción inicial).
- **Intermediario**: precio mínimo + 50 %, redondeado al peso hacia arriba (mismo cálculo que en «Preparar publicación»). Los juguetes sin precio mínimo quedan desactivados y la ventana avisa cuántos son.
- **Manual**: cada juguete muestra una casilla para escribir su precio (se llena con el precio al público). Ese precio solo se usa en el PDF; **no modifica** el precio objetivo, mínimo ni ningún otro dato del juguete. Los marcados sin precio no se incluyen y se avisa.

La opción elegida y los precios manuales se recuerdan en este navegador para el siguiente catálogo.

**Impacto en datos**: ninguno en la BD. Preferencias en `localStorage` (`pallet-catalogo-prefs`: `tipo`, `manual`).

**Archivos**: `wwwroot/js/catalogo.js`, `wwwroot/css/tema.css`.

## 2026-12-12 · Catálogo: descripción breve y sin avisos de disponibilidad

**Cambiado**
- Se quitaron del catálogo los avisos «¡Quedan N!» / «¡Última pieza!» y la palabra «disponibles» de la portada (ahora dice, por ejemplo, «11 juguetes»).
- Cada ficha muestra una **descripción breve**: la primera frase de la *descripción comercial* del juguete o, si no tiene, sus *características* (hasta unos 140 caracteres). Nunca se inventa; si el juguete no tiene ninguna, la ficha va sin descripción y la ventana avisa cuántos están así.
- Para que quepa sin achicar la foto, las páginas pasan a **3 columnas × 2 filas** (siguen siendo 6 juguetes por página).

**Archivos**: `wwwroot/js/catalogo.js`.

## 2026-12-12 · Catálogo en PDF para compartir

**Agregado**: botón **Catálogo** en Inventario. Arma un PDF tamaño A4 listo para mandar por WhatsApp o correo:
- **Portada** colorida con el título, el subtítulo (por omisión, el mes y año), cuántos juguetes hay disponibles, las categorías y un collage de hasta 6 fotos con su precio.
- **Fichas de 6 juguetes por página**, ordenadas por categoría: foto, categoría (con color propio), nombre, condición, precio destacado Número de página al pie.
- Solo juguetes **disponibles** (sin agotados ni apartados) con **tu precio** (objetivo o, si no hay, el sugerido). Sin datos de contacto. Los que no tienen precio no se pueden incluir; los que no tienen foto salen con «Foto próximamente».
- Antes de generarlo se pueden quitar juguetes (se recuerdan para la próxima vez) y cambiar título y subtítulo. En el celular, **Compartir** abre el menú del teléfono cuando el navegador lo permite.

El PDF se genera en el navegador, sin librerías nuevas ni internet (cada página es una imagen). Sin cambios en el servidor.

**Archivos**: `wwwroot/js/catalogo.js` (nuevo), `wwwroot/index.html` (botón y script), `wwwroot/js/app.js` (acción «catalogo»), `wwwroot/css/tema.css` (ventana).

## 2026-12-11 · Generador de videos promocionales (Remotion)

**Agregado**: sección **Videos promocionales**. Genera un carrusel vertical MP4 (H.264, 30 FPS, 1080 × 1920) con intro «¡DESCUBRE NUESTRAS PROMOCIONES!», una escena de ~3 s por juguete (foto original, nombre y precio en MXN con etiqueta animada) y cierre con datos de contacto.
- Modalidades: general, por categoría, seleccionados (en el orden elegido), ofertas (solo con precio de comparación en la BD) y novedades (fecha de ingreso).
- Formatos: Instagram Stories / Reels, TikTok, Facebook Reels y WhatsApp Status, cada uno con su zona segura.
- Filtros: categoría, destacados (★), excluir agotados, orden y máximo de juguetes. Vista previa (4 juguetes a media resolución) e historial con descarga.
- Configuración: nombre comercial, logotipo, teléfono, WhatsApp y redes; textos de intro y cierre; música y efectos (incluidos, generados por código propio) o pista propia con licencia.

**Reglas**: solo lectura de productos y precios. No entran juguetes sin foto válida, sin precio de venta (`PrecioObjetivo`), retirados o sin piezas vendibles (`Ventas.DisponibleVentaAsync`). «En tiendas» = `PrecioMexico` cuando es mayor; el precio promocional sale de `precios_producto` vigente solo si se elige la plataforma. No se calculan % de descuento.

**Impacto en datos**: ninguno en la BD (sin cambios de esquema). Archivos nuevos en `datos/videos` (configuración, destacados, historial, MP4 y bitácoras de render).

**Archivos**: `Servicios/Videos/*`, `Endpoints/VideosApi.cs`, `Program.cs` (registro), `wwwroot/js/videos.js`, `wwwroot/css/videos.css`, `wwwroot/index.html`, `wwwroot/js/app.js` (pestaña), `appsettings.json` (`Videos`), carpeta `video-promos/` (proyecto Remotion), `tests/.../VideosTests.cs`. Requiere Node.js; ver `video-promos/README.md`.

## 2026-12-01 · Apartar un juguete con su precio de venta

**Agregado**: botón **Apartar** en las tarjetas y la tabla del inventario y en la ficha del juguete. Abre una ventana corta:
- **Precio al que se venderá (por pieza)**, con botones de un clic: tu precio objetivo, sugerido, intermediario, mínimo y precio en México.
- Piezas a apartar (no más de las disponibles), fecha, cliente (obligatorio), por dónde te contactó (opcional) y notas (entrega, anticipo acordado…).
- Muestra el total a cobrar, la ganancia estimada (sin gastos de envío o comisiones) y avisa si el precio queda debajo del mínimo.

Registra una venta en estado **Apartado** con ese precio (el mismo registro que ya existía en Ventas): la pieza deja de contar como disponible, la etiqueta «Apartado» del inventario muestra precio y cliente, y en Ventas sigue el flujo de siempre (Marcar pagado → Registrar cobro → Entregado). Sin cambios en el servidor ni en las reglas de negocio.

**Archivos**: `wwwroot/js/ventas.js` (`apartarForm`), `wwwroot/js/app.js` (botones y etiqueta), `wwwroot/js/publicar.js` (se comparte `opcionesPrecio`), `wwwroot/css/tema.css` (acciones de la tarjeta en 2 × 2).

## 2026-11-28 · Precio en México como opción de «Precio a publicar»

**Agregado**: debajo de «Precio a publicar» hay botones de un clic: **Tu precio objetivo**, **Sugerido**, **Intermediario** (mínimo + 50 %), **Mínimo** y **Precio en México** (solo los que existan para el juguete). El campo sigue tomando por defecto tu precio objetivo; el botón del precio elegido queda marcado. Si publicas al precio en México o más, el estilo OFERTA no muestra «en tiendas» tachado ni % de ahorro (solo aparece cuando hay ahorro real).

El mínimo y el intermediario se redondean hacia arriba al peso, para no quedar nunca debajo del mínimo. **Archivos**: `wwwroot/js/publicar.js` (`opcionesPrecio`), `wwwroot/css/tema.css` (`.pub-pre`).

## 2026-11-28 · «Preparar publicación» con formatos y estilos creativos

**Cambiado**
- La ventana ahora tiene 4 pasos: **formato** → **estilo creativo** → **datos y vista previa** → **textos**.
- **Formatos**: historia de WhatsApp (1080 × 1920), publicación de Facebook (1080 × 1080), grupos de Facebook (1080 × 1080, con disponibilidad y llamado a comentar o enviar inbox), Facebook Marketplace (1080 × 1080, condición; título para copiar y fotos originales) e historia de Instagram (se conserva la que ya existía, con zona segura).
- **Estilos**: BOOM, OFERTA, DIVERTIDO, PREMIUM, SORPRESA y MINIMALISTA, cada uno con una composición distinta (no es la misma plantilla con otros colores). Miniaturas con la foto real para elegir.
- **OFERTA**: si el juguete tiene «precio en México» mayor que el precio a publicar, muestra «En tiendas $X» tachado y el % de ahorro; con 3 piezas o menos, «¡Últimas N piezas!». Nada se inventa: sin esos datos no se muestran.
- **Textos**: 4 o 5 alternativas por canal (curiosidad, descripción comercial, divertido, venta directa, llamado a la acción), con emojis y hashtags según el tipo de juguete, el canal y el estilo. Editables antes de copiar.
- **Llamado a la acción** automático por canal (p. ej. «Comenta «LO QUIERO» o envíame inbox» en grupos), con opción de escribir uno propio.
- Se recuerdan en el equipo el último formato y estilo.
- Nueva plataforma en el catálogo: **Facebook (perfil o página)**, para registrar las publicaciones normales de Facebook (se agrega sola al iniciar, sin tocar lo capturado).

**Archivos**: `wwwroot/js/publicar.js` (reescrito), `wwwroot/css/tema.css` (ventana de publicación), `wwwroot/js/app.js` (etiqueta «En Marketplace»/«En Facebook» y texto del botón), `Data/Esquema.cs` (plataforma «facebook»), `README.md`.

**Validación**: 103 pruebas automáticas; prueba de navegador que genera las 30 combinaciones (5 formatos × 6 estilos) y las revisa visualmente, descarga, registro en WhatsApp y Facebook, textos y celular sin desbordes; regresión de inventario sin errores.

## 2026-11-27 · Precio intermediario, filtro de foto y botón «al inicio»

**Agregado**
- **Precio intermediario** = precio mínimo + 50 % de ese mínimo (mínimo × 1.5). Se calcula al vuelo, no se guarda en la base de datos: si cambia el mínimo, cambia solo. Aparece en:
  - Inventario: tarjetas («Mínimo · Intermediario · costo») y columna «Intermediario» en la vista de tabla.
  - Inicio: columna en la tabla de precios.
  - Ficha del juguete: renglón «Precio intermediario (mínimo + 50 %)», calculado sobre el precio mínimo guardado del juguete.
  - Simulador: renglón en la comparación por pieza (cuánto ganas y con qué margen).
  - Exportación de inventario a Excel: columna «Precio intermediario» al final (las columnas anteriores no cambian de lugar).
- **Filtro de foto** en Inventario: «Con y sin foto», «Con foto» o «Sin foto»; se combina con los demás filtros y etiquetas.
- **Botón para regresar al inicio de la lista** en Inventario: flecha ↑ que aparece al bajar y lleva arriba, con el cursor en la búsqueda.

**Archivos**: `wwwroot/index.html` (filtro `fFoto` y botón `invArriba`), `wwwroot/js/app.js` (`precioIntermediario`, columnas, filtro y botón), `wwwroot/js/precios.js` (simulador), `wwwroot/css/tema.css` (botón flotante). Sin cambios en backend ni en reglas de negocio.

**Validación**: 103 pruebas automáticas; prueba de navegador nueva (valores en tarjetas, tabla, inicio, ficha y simulador; filtro con/sin foto; botón en computadora y celular) y regresión de inventario, inicio, simulador y completar datos sin errores.

## 2026-11-23 · Rediseño de la interfaz con Bootstrap 5.3

**Objetivo**: apariencia de producto empresarial moderno (SaaS/ERP), navegación clara y consistencia entre módulos, sin tocar la lógica.

**Diagnóstico previo**
- Navegación en pestañas horizontales que se desbordaban en pantallas medianas; sin iconografía ni migas de pan.
- Tres familias tipográficas (Bricolage Grotesque, Figtree, IBM Plex Mono) y etiquetas en mayúsculas monoespaciadas: jerarquía poco clara.
- Botones con solo dos variantes; formularios sin anillo de foco ni estados de validación; tablas con encabezados monoespaciados.
- Análisis comercial con 10 pastillas en dos renglones; indicadores sin íconos; modales sin separación de encabezado y acciones.
- Choques de nombres con Bootstrap detectados: `.row`, `.btn`, `.card`, `.alert`, `.modal`, `.toast`, `.col`, `.small`.

**Cambiado**
- **Bootstrap 5.3.3** y **Bootstrap Icons 1.11.3** como archivos locales en `wwwroot/vendor/` (funcionan sin internet), con sus licencias MIT. Sin JavaScript de Bootstrap (no hace falta).
- **Layout**: barra lateral oscura con íconos y secciones (General / Gestión), contraíble a solo íconos en escritorio (se recuerda en el equipo) y panel deslizable con ☰ en celular y tableta; barra superior fija con migas de pan, título de la sección, tipo de cambio, estado y usuario.
- **Sistema de diseño** en `css/tema.css`: paleta sobria (azul #2750D8), tipografía Inter con escala consistente, sombras suaves, radios uniformes, modo oscuro automático.
- **Componentes**: botones con jerarquía (primario, secundario, éxito, peligro, advertencia) sobre variables de Bootstrap; campos y selectores tipo `form-control`/`form-select` con foco y validación visual; filtros agrupados en tarjeta con ícono de búsqueda; tablas con encabezado diferenciado y hover; insignias para estados; indicadores con ícono según su tipo; modales con encabezado y pie separados; avisos con ícono; pestañas de Análisis comercial con ícono y subrayado.
- **Capa de compatibilidad** para las clases propias que coinciden con Bootstrap (no se renombró nada que use la lógica).

**Archivos**
- Nuevos: `wwwroot/css/tema.css`, `wwwroot/js/layout.js` (solo presentación: barra lateral, menú móvil, migas de pan), `wwwroot/vendor/bootstrap/`, `wwwroot/vendor/bootstrap-icons/`.
- Modificados: `wwwroot/index.html` (estructura del layout, carga de estilos, íconos en navegación y acciones), `wwwroot/js/app.js` (ícono en cada indicador `kpi()` y en el botón de cerrar de los modales).
- Sin cambios: backend, reglas de negocio, ids, `data-tab`, `data-act`, `data-sub` y eventos.

**Validación**: 103 pruebas automáticas; 15 pruebas de navegador de módulos anteriores sin errores (en celular, la navegación se abre con ☰); capturas en escritorio, barra contraída, celular y modo oscuro.

## 2026-11-23 · «Recalcular precios» (objetivo y mínimo) y actualización al cambiar márgenes

**Por qué**: el precio objetivo se guardaba una sola vez (al escanear o con «Usar precio sugerido») y «Recalcular precios mínimos» solo tocaba el mínimo. Sin manifiesto, los primeros juguetes escaneados cargaban casi toda la inversión, y su objetivo quedaba muy alto aunque el costo bajara después.

**Cambiado (a petición del usuario)**
- Inventario › Valor del pallet › **Recalcular precios**: muestra la lista de cambios (costo, objetivo y mínimo antes → después; aviso si un anuncio publicado tiene otro precio) y, al aplicar, actualiza el **precio objetivo y el mínimo de todos** los juguetes con su costo actual (real o estimado) y los márgenes vigentes. Reemplaza también los objetivos escritos a mano. Sin datos suficientes, el juguete conserva sus precios.
- Análisis comercial › Márgenes: al guardar o eliminar un objetivo se abre esa revisión; botón **Actualizar precios con estos márgenes**.
- `POST /api/productos/recalcular-precios` (`{ aplicar: false|true }`). Prueba automática nueva.
- Los precios de los anuncios ya publicados no cambian solos: hay que actualizarlos en cada plataforma.

**Impacto en datos**: solo al aplicar.

## 2026-11-23 · Historia de Instagram en «Preparar publicación»

**Agregado (a petición del usuario)**
- Sección **Historia de Instagram**: imagen vertical 1080×1920 con franjas libres arriba y abajo (12 % cada una) para que el nombre de la cuenta y la barra de respuesta de Instagram no tapen el precio; texto corto para agregar con «Aa»; descargar, copiar, compartir y «Ya lo publiqué: registrar» (plataforma Instagram).
- Como en WhatsApp, la publicación es manual: la aplicación prepara la imagen y el texto.
- El catálogo de plataformas agrega las que falten (p. ej. Instagram en bases creadas antes), sin modificar las existentes.

**Impacto en datos**: puede agregar la plataforma «Instagram» si no existía.

## 2026-11-23 · Sin IVA ni promoción en los precios

**Cambiado (a petición del usuario: lo que costó el pallet ya incluye IVA)**
- El precio mínimo y el sugerido ya no suman IVA aunque haya datos fiscales guardados de antes. Se quita la sección «Situación fiscal»; la pestaña se llama **Márgenes**.
- Se quita el campo «Descuento promocional» (no se usaba en ningún precio que muestre la aplicación) y el campo «Plataforma» de los objetivos (sin tarifas no tenía efecto).
- Prueba nueva: con «cobro IVA» guardado, el sugerido sigue siendo costo ÷ 0.70.

**Impacto en datos**: ninguno; la configuración fiscal y los descuentos guardados se conservan sin uso.

## 2026-11-23 · Textos de precio objetivo y de lotes sin valor

**Cambiado**
- Al escanear, la explicación ya no dice «Objetivo: precio más bajo registrado × tipo de cambio» (texto antiguo, ese valor no se usaba). Ahora explica que el precio objetivo (sugerido) y el mínimo salen del costo por pieza (prorrateo proporcional al valor) y de los márgenes de «Márgenes y fiscal».
- El costeo proporcional ya no reporta «El lote 4b80ffc349ed no tiene valor…»: nombra el juguete, su condición y piezas (p. ej. «El juguete 002 · Peluche (Nuevo sellado, 1 pza.)…») y dice cómo resolverlo. Prueba unitaria nueva.

**Impacto en datos**: ninguno.

## 2026-11-21 · «Completar datos» para todos

**Agregado (a petición del usuario)**
- Botón **Completar datos (N)** en Inventario, visible cuando hay juguetes con código de barras numérico (8 a 14 dígitos) y datos vacíos (categoría, marca, características, foto, o sin referencia de mercado ni precio en México).
- Ventana con avance: consulta uno por uno (`POST /api/productos/{id}/completar-datos`), registra qué se llenó en cada juguete, **se detiene sola al agotarse el límite de UPCitemdb** (429, con la hora de reinicio) y se puede detener a mano. Resumen: completados, sin datos, con error y pendientes.
- Los códigos ya consultados no gastan consultas (caché); los que no están en ninguna base siguen contando como pendientes de datos.

**Impacto en datos**: solo en los juguetes que se completan.

## 2026-11-21 · «Completar datos desde UPCitemdb»

**Agregado (a petición del usuario)**
- Botón en la ficha del juguete (si tiene código de barras): consulta el código (UPCitemdb y, si no, Open Products Facts; respeta la caché y el límite diario) y llena **solo campos vacíos**: nombre (solo si está vacío o es el mismo código), categoría, marca, modelo, características, peso, medidas, referencia de mercado (si no hay precio en México), precio de lista, y hasta 3 fotos si el juguete no tiene ninguna.
- `POST /api/productos/{id}/completar-datos`; la descarga de fotos se comparte con «imágenes de UPCitemdb».
- Sin datos: aviso con botones para buscar el código en Google y Amazon México.
- Nota: llenar la referencia de mercado cambia el reparto del costo estimado; tras completar varios juguetes conviene «Recalcular precios mínimos» o aplicar el costeo.

**Impacto en datos**: solo en el juguete que se completa.

## 2026-11-21 · Respeto del límite de UPCitemdb

**Cambiado**
- Verificado con los encabezados reales de la API: el plan gratuito es de 100 consultas por IP y responde 429 con `X-RateLimit-Reset` (hora de reinicio) y `Retry-After`. Su documentación advierte que seguir consultando estando bloqueado puede alargar el bloqueo.
- Al recibir 429 la aplicación guarda la hora de reinicio y **no vuelve a consultar UPCitemdb hasta entonces**; los códigos nuevos se buscan en Open Products Facts y el mensaje dice a qué hora se reinicia.
- `GET /api/codigo-barras-estado` y aviso en «Escanear código»: «quedan N consultas gratuitas hoy» (de `X-RateLimit-Remaining`) o «sin consultas, se reinicia el …».

**Impacto en datos**: ninguno.

## 2026-11-21 · Segunda fuente para códigos de barras

**Agregado (a petición del usuario: varios juguetes no traían resultados)**
- **Open Products Facts** (API v2 `https://world.openproductsfacts.org/api/v2/product/<código>.json`, gratuita y sin registro) como segunda fuente: se consulta si UPCitemdb no tiene el código, si se agotó su límite diario (429) o si no responde. Llena nombre, marca, categoría, contenido e imágenes; **no trae precios**.
- Verificado el 2026-11-21: la API responde; su categoría de juguetes tenía 101 productos, así que su cobertura es baja.
- Los «no encontrado» guardados antes se vuelven a preguntar solo a Open Products Facts (sin gastar consultas de UPCitemdb); el resultado queda en la caché con su fuente.
- Si ninguna base lo tiene: botones para buscar el código en Google y en Amazon México (búsqueda por código verificada).
- Las pruebas automáticas no salen a internet (`CodigoBarras:UrlOpenProductsFacts` a un puerto cerrado).

**Opciones con más cobertura (no implementadas: requieren registro y pago)**: plan de pago de UPCitemdb, Barcode Lookup, Go-UPC, UPC Database.

**Impacto en datos**: ninguno en el esquema.

## 2026-11-20 · Escanear un código existente suma una pieza

**Cambiado (a petición del usuario)**
- En «Escanear código», si el código ya está en el inventario se suma **una pieza** automáticamente (antes se abría el juguete para editar la cantidad). La ventana se queda abierta y vacía para el siguiente escaneo, con **Deshacer** (ajuste de −1) y **Abrir juguete**.
- `POST /api/productos/{id}/sumar-pieza`: suma al lote vendible del pallet con fecha de compra más reciente; queda como movimiento «ajuste» con motivo «Escaneo de código de barras: +1 pieza» y revisa las publicaciones del juguete.
- Un código nuevo sigue abriendo el alta con los datos de UPCitemdb.
- Prueba automática del +1 y del deshacer.

**Impacto en datos**: ninguno en el esquema.

## 2026-11-20 · Botón «Borrar todos los datos»

**Agregado (a petición del usuario, para quitar datos de prueba)**
- Ajustes › **Borrar todos los datos…**: ventana que dice cuántos pallets, juguetes y ventas se borrarán, ofrece descargar el respaldo JSON y exige escribir **BORRAR**.
- `POST /api/datos/borrar-todo` (`{ confirmacion: "BORRAR" }`): copia la base con `VACUUM INTO` a `datos/respaldos/pallet-antes-de-borrar-<fecha>.db`, borra en una transacción los datos capturados y mueve las fotos a `datos/respaldos/imagenes-antes-de-borrar-<fecha>`. Deja un registro en la bitácora.
- Se conservan: configuración (Ajustes), plataformas, objetivos generales y por categoría, situación fiscal, tarifas, usuarios y caché de códigos de barras.
- Prueba automática: sin la palabra no borra; con ella borra, deja respaldo, conserva la configuración y permite capturar de nuevo.

**Impacto en datos**: solo cuando el usuario lo confirma.

## 2026-11-20 · Se quita «Descuento sobre el precio en México»

**Quitado (a petición del usuario)**
- El campo de Ajustes «Descuento sobre el precio en México (%)» ya no se usaba en ningún cálculo: el precio objetivo y el mínimo salen del costo por pieza más el margen (Márgenes y fiscal). Se quita de la pantalla para no confundir.

**Impacto en datos**: ninguno; la columna `configuracion.DescuentoSugerido` se conserva sin uso.

## 2026-11-20 · Más tiendas en la búsqueda de precios

**Agregado**
- Tiendas nuevas en «Precio en tiendas de México»: **Juguetron**, **Juguetibici** y **Amazon México**, cada una con su campo de precio. El precio en México es el promedio de las seis tiendas que tengan precio.
- Búsquedas verificadas el 2026-11-20 en navegador: Juguetron `https://www.juguetron.mx/<término>?_q=<término>&map=ft` (resultados con precios) y Amazon México `https://www.amazon.com.mx/s?k=<término>`.
- Juguetibici: no se encontró tienda en línea propia (su catálogo en línea aparece en Rappi); por decisión del usuario su botón busca «Juguetibici + nombre» en Google.
- Exportación a Excel (CSV) del inventario con las tres columnas nuevas. Prueba automática del promedio.

**Impacto en datos**: migración no destructiva; columnas `PrecioJuguetron`, `PrecioJuguetibici` y `PrecioAmazon` en `productos` con valor 0. El precio en México de los juguetes existentes no cambia hasta que se editen. Un cliente que no envíe estos campos no los borra.

## 2026-11-20 · Código de barras con la cámara del celular

**Agregado**
- Botón **Cámara** junto al campo del código en «Escanear código» y en el alta del juguete: abre la app de cámara del celular (`<input type="file" capture="environment">`), lee el código de la foto y lo busca como si se hubiera escaneado.
- Por qué con foto y no con video en vivo: la aplicación se abre en el celular por `http://192.168.x.x` (sin HTTPS) y ahí los navegadores no permiten la cámara en vivo (`getUserMedia` exige conexión segura). La cámara del celular sí se puede abrir en cualquier conexión.
- Lectura: `BarcodeDetector` del navegador si existe (Chrome en Android); si no (iPhone), ZXing 0.21.3 incluido en `wwwroot/vendor/zxing` con su licencia Apache-2.0; se carga solo al usarlo y no necesita internet. Prueba girando la foto y con varios tamaños.
- Si la foto no tiene un código legible, avisa y pide repetirla o escribir los números.
- La fila del código se acomoda en dos líneas en pantallas angostas.

**Impacto en datos**: ninguno.

## 2026-11-20 · Pallets en pesos y sin manifiesto

**Cambiado (a petición del usuario: el pallet se compró en pesos y no hay manifiesto)**
- «Nuevo pallet» viene en **Pesos (MXN)** por omisión; el tipo de cambio solo aparece al elegir dólares. País de origen vacío por omisión.
- Ayudas del formulario: el costo es lo que pagaste en total; el valor de mercado se captura solo si hay manifiesto (si no, se deja vacío).
- Guía de Inicio: el paso del valor de mercado es opcional («solo si tienes manifiesto»), no cuenta en el avance y ya no aparece como «siguiente paso»; con los demás pasos hechos muestra «¡Todo listo!».

**Para corregir un pallet capturado en dólares**: Análisis comercial › Pallets y costos › (pallet) › Editar pallet › Moneda: Pesos (MXN) › Guardar. El costeo queda «Desactualizado»: vuelve a aplicarlo y usa «Recalcular precios mínimos».

**Impacto en datos**: ninguno automático; los pallets existentes no se modifican.

## 2026-11-20 · Sin inicio de sesión

**Cambiado (a petición del usuario)**
- La aplicación ya no pide usuario ni contraseña: abre directo en Inicio, en la computadora y en el celular. Se oculta el botón de cuenta.
- Cada petición entra como el usuario «local» (así aparece en la bitácora de auditoría y en el historial de costeos).
- Interruptor en `appsettings.json` → `Auth:Requerido` (predeterminado `false`). Con `true` vuelve el inicio de sesión tal como estaba.
- Prueba nueva del modo sin inicio de sesión; las pruebas de seguridad se ejecutan con el inicio de sesión activado.

**Riesgo aceptado**: cualquier persona en la misma red Wi‑Fi puede abrir la aplicación y modificar los datos.

**Impacto en datos**: ninguno. Los usuarios que ya existían se conservan en la base por si se reactiva el inicio de sesión.

## 2026-11-20 · Simulador de precios sencillo

**Cambiado (a petición del usuario)**
- El simulador ya no pide plataforma, categoría, peso, tipo de publicación, modalidad, medio de pago ni fecha de tarifa.
- Ahora solo se elige el **juguete**, el **precio** a probar (por omisión, el sugerido) y las **piezas**. Muestra en grande si **ganas o pierdes** y cuánto, la ganancia por pieza y el margen.
- Indicadores: costo por pieza (real o estimado), precio mínimo, precio sugerido y precio de equilibrio (= costo).
- Tabla de comparación: tu precio, sugerido, mínimo y precio de mercado de referencia, con lo que ganas o pierdes en cada uno.
- Ganancia = precio − costo por pieza, antes de impuestos y de los gastos de la venta.

**Impacto en datos**: ninguno.

## 2026-11-19 · Inventario en tarjetas con etiquetas; sin tarifas por plataforma

**Cambiado (a petición del usuario)**
- Se eliminó la sección de **tarifas por plataforma**. La pantalla de Análisis comercial ahora se llama **Márgenes y fiscal** y conserva solo los objetivos de rentabilidad y la situación fiscal.
- El precio mínimo y el sugerido (al escanear, «Recalcular mínimos», Inicio e Inventario) se calculan siempre como **venta directa**: costo de la pieza + margen. Las tarifas que ya estuvieran capturadas no se borran de la base, pero ya no se usan en esta sugerencia.
- Se quitó de la guía de Inicio el paso «Captura las tarifas».

**Agregado**
- Inventario en **tarjetas con foto** (vista inicial) y opción **Tabla** simplificada; la vista elegida se recuerda en el equipo.
- **Etiquetas de estado** por juguete: Disponible, Quedan N, Agotado, Apartado, En Facebook / WhatsApp / Mercado Libre, Sin publicar, Sin foto, Sin precio, Bajo el mínimo. Arriba, cada etiqueta muestra cuántos juguetes la tienen y un clic filtra por ella.
- «Valor del pallet» queda plegado en una línea de resumen para dar espacio al inventario.
- El costo promedio por pieza del encabezado ahora usa el costo de cada juguete (real o estimado), no la inversión entre las piezas registradas.

**Impacto en datos**: ninguno en el esquema. Los precios mínimos guardados no cambian hasta que se use «Recalcular precios mínimos».

## 2026-11-19 · Preparar publicación (Facebook Marketplace y WhatsApp)

**Agregado**
- Botón **Preparar publicación** en la ficha del juguete y **Publicar** en cada renglón del Inventario.
- Arma, con los datos del juguete: título, precio (tu precio objetivo o el sugerido; el mínimo solo se muestra como referencia y no se publica), condición del lote con más piezas, descripción (marca, modelo, características, accesorios, edad, medidas, peso, zona de entrega, formas de pago y cierre).
- Imagen cuadrada 1080×1080 para Marketplace e imagen vertical 1080×1920 para historia de WhatsApp, con la foto principal, nombre, condición y precio; descarga de las fotos del juguete; botón «Compartir» cuando el navegador lo permite.
- Zona de entrega, formas de pago y cierre se recuerdan en el equipo (navegador).
- «Ya lo publiqué: registrar» crea la publicación (plataforma, precio, existencias) para que la aplicación avise si se vende por otro canal.
- Aviso si el precio queda debajo del mínimo o si el juguete no tiene fotos.

**Por qué es manual**: Facebook Marketplace (publicaciones personales) y los estados de WhatsApp no ofrecen una API para publicar desde otra aplicación; se copia y pega.

**Impacto en datos**: ninguno en el esquema; solo se agregan registros de publicación cuando el usuario lo confirma.

## 2026-11-19 · Inicio guiado para quien empieza a vender

**Agregado**
- La pestaña «Resumen» ahora es **Inicio**:
  - **Guía paso a paso** con el siguiente paso destacado y un botón que lleva a cada pantalla.
  - **Tu pallet en números**: juguetes y piezas, inversión, costo promedio por pieza (real o estimado), valor de mercado con avance de registro contra el manifiesto, recuperado y ganancia; filtro por pallet.
  - **Precio de cada juguete**: costo por pieza, mínimo, sugerido y tu precio.
  - **Glosario** de términos.
- Botón «Usar el precio sugerido» para los juguetes sin precio de venta (`POST /api/productos/aplicar-sugeridos`).
- Inventario: columna **Mínimo**; el costo por pieza muestra el real o el estimado («est.»).
- `GET /api/productos/precios`: costo, mínimo y sugerido de todos los juguetes con el mismo cálculo del escaneo.

**Cambiado**
- Se quitaron de Inicio indicadores que confundían al empezar: utilidad neta negativa por la inversión aún no recuperada y precio promedio con el costo anterior.
- El aviso de «sin precio en México» se reemplazó por «sin datos para calcular su precio» (el precio ya se calcula también con el código de barras).
- Sin pallet registrado no se muestra una inversión de ejemplo.

## 2026-11-19 · «Recalcular mínimos» con el criterio del mejor canal

**Cambiado**
- **Recalcular precios mínimos** usa el mismo cálculo que la sugerencia al escanear: mínimo del mejor canal (costo real o estimado + comisiones y envíos + margen mínimo; venta directa sin tarifas). Antes: mínimo = costo real (sin comisiones ni margen) o la estimación proporcional con el precio en México.
- Los juguetes sin datos suficientes conservan su mínimo y se listan en el aviso.
- El cálculo vive en un solo servicio (`SugeridorPrecios`) para el escaneo y el recálculo.

**Datos**
- Sin cambios de estructura. Al presionar el botón se reemplazan los mínimos actuales (pide confirmación).

## 2026-11-18 · Precio sugerido y mínimo al escanear

**Agregado**
- Al escanear el código de barras (o al capturar precio en México, cantidad o pallet) se calculan y llenan el **precio objetivo** y el **mínimo**: referencia de mercado (precio en México o promedio de precios de EE. UU. × tipo de cambio) → costo por pieza (real o estimado proporcional) → motor de precios en el mejor canal (o venta directa sin comisiones si no hay tarifas). Con explicación de cada paso y avisos.
- Pallet: campo opcional **valor de mercado estimado** (manifiesto, en la moneda de compra) para que el estimado sea estable desde el primer juguete.
- Juguete: **valor de referencia** guardado; el costeo proporcional lo usa cuando no hay precio en México ni valor relativo del lote.
- 6 pruebas nuevas (5 unitarias, 1 de integración): 96 en total.

**Cambiado**
- El código de barras ya no pone como objetivo el precio más bajo de EE. UU. convertido; el objetivo y el mínimo salen del motor de precios.

**Datos (migración automática, no destructiva)**
- Columnas nuevas `ValorReferencia`, `ValorReferenciaOrigen` (productos) y `ValorMercadoEstimado` (pallets), vacías en los registros existentes.

## 2026-11-18 · Precio de lista en dólares con conversión

**Agregado**
- Selector **MXN / USD** en el precio de lista. En USD se convierte con el tipo de cambio del día (redondeado al peso) y se guardan el monto en dólares y el tipo de cambio usado; se muestran en la ficha y en el CSV del inventario.
- Al escanear un código de barras, el precio de lista se llena con el monto en dólares de UPCitemdb (selector en USD).
- Sin tipo de cambio del día no se acepta un precio en dólares (nunca se guardan dólares como pesos).
- 1 prueba de integración nueva: 90 en total.

**Datos (migración automática, no destructiva)**
- Columnas nuevas `PrecioListaUsd` y `PrecioListaTipoCambio` en `productos` (vacías en los juguetes existentes, que siguen en pesos).

## 2026-11-18 · Fase 5 — Integraciones con APIs oficiales

**Agregado**
- Análisis comercial › Integraciones: cuentas por plataforma con capacidades declaradas según la documentación oficial.
- Mercado Libre: conexión OAuth 2.0 (con PKCE opcional y opción de pegar la dirección de regreso), renovación de token, vínculo de anuncios, pausar/reactivar/ajustar piezas, enviar precio, importar pedidos pagados con comisión y envío reales, detectar cancelaciones y proponer cobros estimados.
- Meta: catálogo de Facebook/Instagram/WhatsApp — agotado/disponible y piezas (`quantity_to_sell_on_facebook`).
- «Leer plataforma» genera propuestas; solo se aplican las marcadas y confirmadas. Resultado por propuesta e historial; bitácora técnica sin secretos.
- Credenciales cifradas (Data Protection; DPAPI en Windows), nunca devueltas ni respaldadas; captura solo desde la PC principal.
- 9 pruebas nuevas (6 unitarias, 3 de integración con plataformas simuladas): 89 en total.

**Pendiente**
- Amazon México: no se pudo consultar su documentación oficial; no se programó sin verificarla.

**Datos (migración automática, no destructiva)**
- Tablas nuevas `integracion_cuentas`, `sincronizacion_lotes`, `sincronizacion_propuestas`, `integracion_eventos`; columnas nuevas en `publicaciones` y `ventas`. Carpeta nueva `datos/claves` (claves de cifrado; no se sube al repositorio).

## 2026-11-18 · Fase 4 — Inteligencia comercial: competencia, dashboard y reportes

**Agregado**
- Competencia: precios de productos similares con plataforma o tienda, marca, modelo, condición, código de barras, características, foto, envío, URL, vendedor y fecha; vigentes o descartados.
- Estadística del mercado (mínimo, máximo, promedio, mediana), diferencia % y posición competitiva con banda configurable (±5 %); aviso si el mercado está debajo de tu mínimo; resumen en la ficha del juguete.
- Dashboard ejecutivo con filtros por fecha, pallet, categoría, juguete y plataforma: inversión, ingresos, costo vendido, gastos comerciales, utilidad bruta y neta estimada, margen, ROI, capital recuperado y pendiente; indicadores de inventario (disponibles, publicados, vendidos, dañados, incompletos, sin movimiento, antigüedad); ventas y utilidad por plataforma, rentabilidad por categoría, rotación, condición, más y menos rentables, más vendidos, capital por pallet, candidatos a liquidación y evolución de la recuperación.
- Reportes CSV para Excel: ventas, rentabilidad por juguete, plataformas, categorías, capital por pallet, inventario por lote, competencia y candidatos a liquidación.
- Umbrales configurables: días sin movimiento (30) y banda de precio de mercado (±5 %).
- 14 pruebas nuevas (9 unitarias, 5 de integración): 80 en total.

**Corregido**
- Eliminar un juguete sin ventas que tenía publicaciones registradas fallaba por la relación entre tablas; ahora se eliminan sus publicaciones y precios de competencia junto con él.

**Datos (migración automática, no destructiva)**
- Tabla nueva `competencia`; columnas nuevas `DiasSinMovimiento` y `BandaCompetenciaPct` en `configuracion`. No se modifica ningún dato anterior.

## 2026-11-18 · Fase 3 — Ventas, cobros, devoluciones, publicaciones y rentabilidad real

**Agregado**
- Ventas con folio, plataforma, publicación, lote, precio publicado, descuento, gastos por venta (precargados con la tarifa vigente y marcados como estimados), retenciones e importe cobrado.
- Costo histórico por pieza congelado al vender, con su origen (costeo vigente, desactualizado, estimado o sin costeo).
- Cobro separado del registro: solo lo cobrado cuenta como efectivo y capital recuperado.
- Cancelaciones, devoluciones (a inventario vendible o a merma), reembolsos y reclamaciones, con movimientos de inventario y efecto en la utilidad.
- Publicaciones por canal con existencias centrales y avisos para pausar, ajustar o reactivar (control de doble venta).
- Rentabilidad real por periodo, plataforma, juguete y pallet; capital recuperado por pallet.
- Ficha de la venta, vistas «Publicaciones» y «Rentabilidad real», avisos nuevos en Resumen y columnas de utilidad y cobro en Ventas y en la exportación.
- 16 pruebas nuevas (9 unitarias, 7 de integración): 66 en total.

**Cambiado**
- «Ventas cobradas», la gráfica de recuperación, la semana y la utilidad neta usan el importe cobrado y el efectivo neto, no el estado «Pagado».
- Las ventas generan movimientos en el kárdex (venta, cancelación, devolución); la cantidad recibida del lote no cambia.
- Lo vendido se cuenta neto de devoluciones.
- Eliminar una venta solo se permite si está apartada, sin cobro ni incidencias; en otro caso se cancela.
- No se puede ajustar ni reclasificar un lote por debajo de sus piezas vendidas.
- El respaldo JSON incluye las tablas de las fases 2 y 3.

**Datos (migración automática, no destructiva)**
- Respaldo `pallet-antes-de-fase3-*.db` antes de migrar.
- Columnas nuevas en `ventas`; tablas nuevas `venta_detalle`, `venta_gastos`, `venta_incidencias` y `publicaciones`.
- Ventas anteriores: folio por fecha de alta, plataforma por nombre de canal (si coincide), renglones por lote, costo estimado con el costeo vigente, salida en el kárdex de las no canceladas y cobro por su total de las pagadas o entregadas. Ningún monto anterior se modifica. Es idempotente.

## 2026-11-18 · Fase 2 — Plataformas, tarifas y motor de precios

**Agregado**
- Catálogo de plataformas (6 del requerimiento + 4 canales que ya se usaban en ventas), sin tarifas precargadas.
- Tarifas con vigencia e historial ("Nueva vigencia"), criterios por tipo de publicación, modalidad, categoría, medio de pago, rango de precio, peso y tamaño; cargos de la plataforma, gastos del vendedor y retenciones por separado.
- Objetivos de rentabilidad (margen, markup, utilidad fija) por ámbito, con margen mínimo, descuento promocional y redondeo. Objetivo general inicial: margen 30 %, mínimo 10 %, terminación 9.
- Situación fiscal (régimen pendiente, IVA) separada de los gastos.
- Motor de precios: equilibrio, mínimo, objetivo, sugerido, promocional, utilidad, margen, ROI, depósito, retenciones y alertas; nunca sugiere menos del mínimo.
- Pantallas Análisis de productos (filtros, orden, paginación), Simulador de precios y Plataformas y tarifas; rentabilidad por canal en la ficha del juguete; historial de precios recomendados.
- 27 pruebas nuevas (19 unitarias, 8 de integración): 50 en total.

**Datos (migración automática, no destructiva)**
- Tablas nuevas: `plataformas`, `tarifas_plataforma`, `parametros_rentabilidad`, `configuracion_fiscal`, `precios_producto`.
- Se siembran las plataformas, el objetivo general y la situación fiscal "pendiente" solo si no existen. No se modifica ningún dato anterior.

## 2026-11-18 · Fase 1 — Pallets, inventario por lotes y costeo

**Agregado**
- Pallets con moneda, tipo de cambio (DOF o manual), costo convertido, gastos adicionales e inversión total.
- Inventario por lotes (juguete × pallet × condición) con kárdex de movimientos; 7 condiciones; tratamiento de no vendibles.
- Costeo equitativo, proporcional y manual; modos *absorber* o *pérdida* para no vendibles; cuadre exacto al centavo (residuo mayor); simulación; historial inmutable; detección de costeos desactualizados.
- Costo real por pieza en inventario, ficha del juguete y pallet; filtros por pallet y condición.
- Datos comerciales del juguete: marca, modelo, subcategoría, descripción comercial, accesorios, edad, peso y medidas (se llenan desde UPCitemdb en kg y cm), estado comercial y fecha de ingreso.
- Inicio de sesión, usuarios, cambio de contraseña y bitácora de auditoría.
- Proyecto de pruebas xUnit (23 pruebas: 15 unitarias, 8 de integración).
- Documentación en `docs/`.

**Cambiado**
- Toda la API requiere sesión, salvo `/api/auth/*`. Las fotos también.
- La cantidad y el estado de un juguete se derivan de sus lotes. Con un solo lote se siguen editando desde la ficha (queda un ajuste en el kárdex).
- La inversión de Ajustes es la suma de los pallets; el campo queda de solo lectura cuando hay pallets.
- "Recalcular precios mínimos": mínimo = costo real por pieza redondeado hacia arriba; sin costeo, la estimación proporcional anterior.
- Importar desde Excel pide el pallet de los juguetes nuevos.

**Datos (migración automática, no destructiva)**
- Respaldo `pallet-antes-de-fase1-*.db` antes de migrar.
- Se crea "Pallet 1" (MXN) con la inversión de Ajustes; un lote por juguete con su cantidad y condición (nuevo → Nuevo sellado, dañado → Dañado, incompleto → Incompleto) y un movimiento "Saldo inicial".
- No se borra ni modifica ningún registro existente; las columnas `productos.Cantidad` y `productos.Estado` se conservan.

## 2026-11-18 · Fase 0 — Diagnóstico
- Documento `docs/00-diagnostico-y-propuesta.md` y decisiones del usuario. Sin cambios de código.

## Versiones anteriores (resumen)
| Fecha | Cambio |
|---|---|
| 2026-11-06 | Precio mínimo proporcional, precios por tienda (Liverpool, Mercado Libre, Walmart), traducción de características, detalle con carrusel |
| 2026-11-06 | Tipo de cambio DOF diario, precio en México, imágenes por juguete, valor del pallet |
| 2026-11-06 | Simplificación a un solo socio (migración con respaldo) |
| 2026-11-05 | Código de barras con UPCitemdb y precios sugeridos |
| 2026-11-05 | Ejecución en .NET 10 y desde cualquier carpeta (VS Code) |
| 2026-11-02 | Versión inicial: inventario, ventas, gastos, semana, ajustes (C# .NET 8 + SQLite) |
