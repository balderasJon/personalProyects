// ARCHIVO GENERADO a partir de Servicios/Videos/Storyboard/CatalogoCreativo.cs. No editar a mano.
// Regenerar: CATALOGO_REGENERAR=1 dotnet test --filter Catalogo_CopiaTypeScriptCoincide
export const CATALOGO = {
  "version": 1,
  "fps": 30,
  "maxEscenas": 14,
  "maxEfectosPorEscena": 2,
  "maxCortesSecos": 2,
  "maxSonidosPorEscena": 2,
  "duracionMinTotal": 6,
  "duracionMaxTotal": 60,
  "maxTextoCta": 32,
  "maxTextoCtaSecundario": 60,
  "tiposAnuncio": [
    {
      "id": "producto_individual",
      "nombre": "Producto individual",
      "finalidad": "Un juguete contado con varias escenas: hook, exhibición, detalle, precio y llamado."
    },
    {
      "id": "carrusel",
      "nombre": "Carrusel de productos",
      "finalidad": "Varios juguetes en secuencia con un hook y un cierre comunes."
    }
  ],
  "tiposEscena": [
    {
      "id": "hook",
      "nombre": "Gancho inicial",
      "componente": "HookScene",
      "finalidad": "Detener el scroll en el primer segundo con una frase corta y un golpe visual.",
      "duracionMin": 1.2,
      "duracionMax": 3,
      "requiereProducto": false,
      "requiereFoto": false,
      "textoPrincipalObligatorio": true,
      "maxTextoPrincipal": 32,
      "maxTextoSecundario": 48
    },
    {
      "id": "exhibicion",
      "nombre": "Exhibición del producto",
      "componente": "ProductShowcaseScene",
      "finalidad": "Presentar el juguete completo, con su foto original como protagonista.",
      "duracionMin": 2,
      "duracionMax": 5,
      "requiereProducto": true,
      "requiereFoto": true,
      "textoPrincipalObligatorio": true,
      "maxTextoPrincipal": 40,
      "maxTextoSecundario": 60
    },
    {
      "id": "detalle",
      "nombre": "Detalle del producto",
      "componente": "ProductDetailScene",
      "finalidad": "Mostrar una característica real tomada de la descripción del juguete.",
      "duracionMin": 2,
      "duracionMax": 5,
      "requiereProducto": true,
      "requiereFoto": true,
      "textoPrincipalObligatorio": true,
      "maxTextoPrincipal": 40,
      "maxTextoSecundario": 70
    },
    {
      "id": "precio",
      "nombre": "Revelado de precio",
      "componente": "PriceRevealScene",
      "finalidad": "Revelar el precio de la base de datos con énfasis; el precio nunca lo escribe el modelo.",
      "duracionMin": 1.5,
      "duracionMax": 4,
      "requiereProducto": true,
      "requiereFoto": true,
      "textoPrincipalObligatorio": false,
      "maxTextoPrincipal": 32,
      "maxTextoSecundario": 40
    },
    {
      "id": "llamado",
      "nombre": "Llamado a la acción",
      "componente": "CallToActionScene",
      "finalidad": "Indicar qué hacer ahora (escribir, llamar, pedir) con los canales configurados.",
      "duracionMin": 1.5,
      "duracionMax": 4,
      "requiereProducto": false,
      "requiereFoto": false,
      "textoPrincipalObligatorio": true,
      "maxTextoPrincipal": 32,
      "maxTextoSecundario": 60
    },
    {
      "id": "cierre_marca",
      "nombre": "Cierre de marca",
      "componente": "BrandOutroScene",
      "finalidad": "Firmar el anuncio con la identidad visual configurada (logo, nombre, contacto).",
      "duracionMin": 1.5,
      "duracionMax": 4,
      "requiereProducto": false,
      "requiereFoto": false,
      "textoPrincipalObligatorio": false,
      "maxTextoPrincipal": 32,
      "maxTextoSecundario": 48
    }
  ],
  "entradas": [
    {
      "id": "aparecer",
      "nombre": "Aparecer",
      "finalidad": "Entrada suave para escenas calmadas o elegantes."
    },
    {
      "id": "deslizar_arriba",
      "nombre": "Deslizar desde abajo",
      "finalidad": "Dirige la mirada hacia el centro del encuadre."
    },
    {
      "id": "deslizar_lado",
      "nombre": "Deslizar lateral",
      "finalidad": "Da sensación de avance entre productos."
    },
    {
      "id": "escala_rebote",
      "nombre": "Escala con rebote",
      "finalidad": "Impacto lúdico; ideal para perfiles explosivo y divertido."
    },
    {
      "id": "revelado_mascara",
      "nombre": "Revelado con máscara",
      "finalidad": "Descubre el producto como una cortina; crea expectativa."
    },
    {
      "id": "enfoque",
      "nombre": "Desenfoque a enfoque",
      "finalidad": "Entrada cinematográfica que dirige la atención al producto."
    }
  ],
  "salidas": [
    {
      "id": "ninguna",
      "nombre": "Sin salida",
      "finalidad": "La transición se encarga del cambio."
    },
    {
      "id": "desvanecer",
      "nombre": "Desvanecer",
      "finalidad": "Salida suave."
    },
    {
      "id": "deslizar_arriba",
      "nombre": "Deslizar hacia arriba",
      "finalidad": "Continúa el movimiento hacia la siguiente escena."
    },
    {
      "id": "deslizar_lado",
      "nombre": "Deslizar lateral",
      "finalidad": "Empuja la escena fuera del encuadre."
    },
    {
      "id": "escala_salida",
      "nombre": "Reducir",
      "finalidad": "Cierra la escena hacia el centro."
    }
  ],
  "camaras": [
    {
      "id": "estatica",
      "nombre": "Estática",
      "finalidad": "Para leer textos largos sin distracción."
    },
    {
      "id": "zoom_in",
      "nombre": "Acercamiento",
      "finalidad": "Aumenta la tensión y la atención sobre el producto."
    },
    {
      "id": "zoom_out",
      "nombre": "Alejamiento",
      "finalidad": "Revela el producto completo."
    },
    {
      "id": "paneo_horizontal",
      "nombre": "Paneo horizontal",
      "finalidad": "Recorre fotos anchas sin recortarlas."
    },
    {
      "id": "paneo_vertical",
      "nombre": "Paneo vertical",
      "finalidad": "Recorre fotos altas sin recortarlas."
    },
    {
      "id": "parallax",
      "nombre": "Parallax",
      "finalidad": "Separa producto y fondo en capas para dar profundidad."
    }
  ],
  "transiciones": [
    {
      "id": "corte",
      "nombre": "Corte",
      "finalidad": "Cambio seco al ritmo de la música.",
      "duracionSeg": 0
    },
    {
      "id": "fundido",
      "nombre": "Fundido",
      "finalidad": "Cambio suave para perfiles cinemático y premium.",
      "duracionSeg": 0.5
    },
    {
      "id": "deslizar",
      "nombre": "Deslizar",
      "finalidad": "Avance continuo entre escenas.",
      "duracionSeg": 0.45
    },
    {
      "id": "barrido",
      "nombre": "Barrido diagonal",
      "finalidad": "Cambio enérgico con dirección.",
      "duracionSeg": 0.45
    },
    {
      "id": "zoom",
      "nombre": "Zoom de paso",
      "finalidad": "Atraviesa la escena hacia la siguiente; alta energía.",
      "duracionSeg": 0.4
    },
    {
      "id": "destello",
      "nombre": "Destello",
      "finalidad": "Flash blanco breve que marca un golpe de ritmo.",
      "duracionSeg": 0.3
    },
    {
      "id": "circular",
      "nombre": "Revelado circular",
      "finalidad": "Abre la siguiente escena desde el centro.",
      "duracionSeg": 0.5
    }
  ],
  "efectos": [
    {
      "id": "destellos",
      "nombre": "Destellos",
      "finalidad": "Brillos puntuales que señalan lo importante."
    },
    {
      "id": "particulas",
      "nombre": "Partículas",
      "finalidad": "Movimiento ambiental suave que da vida al fondo."
    },
    {
      "id": "confeti",
      "nombre": "Confeti",
      "finalidad": "Celebración; refuerza el revelado de precio o el cierre."
    },
    {
      "id": "rayos",
      "nombre": "Rayos de impacto",
      "finalidad": "Golpe visual en el momento de aparición."
    },
    {
      "id": "explosion_comic",
      "nombre": "Explosión tipo cómic",
      "finalidad": "Marco llamativo detrás del producto o del precio."
    },
    {
      "id": "brillo_barrido",
      "nombre": "Brillo en barrido",
      "finalidad": "Reflejo que cruza el producto o el precio; sensación de calidad."
    },
    {
      "id": "fondo_dinamico",
      "nombre": "Fondo dinámico",
      "finalidad": "Degradado en movimiento con los colores de la identidad."
    },
    {
      "id": "profundidad",
      "nombre": "Profundidad",
      "finalidad": "Sombra y desenfoque de fondo que separan el producto."
    },
    {
      "id": "luces_bokeh",
      "nombre": "Luces bokeh",
      "finalidad": "Luces desenfocadas; atmósfera cinematográfica o premium."
    },
    {
      "id": "lineas_velocidad",
      "nombre": "Líneas de velocidad",
      "finalidad": "Dinamismo para vehículos y acción."
    },
    {
      "id": "anillo_pulso",
      "nombre": "Anillo de pulso",
      "finalidad": "Llama la atención hacia un botón o el llamado a la acción."
    },
    {
      "id": "vineta",
      "nombre": "Viñeta",
      "finalidad": "Oscurece los bordes y concentra la mirada al centro."
    }
  ],
  "animacionesTexto": [
    {
      "id": "palabra_a_palabra",
      "nombre": "Palabra por palabra",
      "finalidad": "Ritmo de lectura natural para frases de gancho."
    },
    {
      "id": "rebote",
      "nombre": "Rebote",
      "finalidad": "Texto lúdico y enérgico."
    },
    {
      "id": "mascara",
      "nombre": "Revelado con máscara",
      "finalidad": "Texto que emerge de una línea; elegante."
    },
    {
      "id": "maquina",
      "nombre": "Máquina de escribir",
      "finalidad": "Suspenso y curiosidad."
    },
    {
      "id": "aparecer",
      "nombre": "Aparecer",
      "finalidad": "Lectura inmediata sin distracción."
    }
  ],
  "musica": [
    {
      "id": "energica",
      "nombre": "Enérgica",
      "finalidad": "Ritmo rápido para el perfil explosivo.",
      "bpm": 128
    },
    {
      "id": "cinematica",
      "nombre": "Cinemática",
      "finalidad": "Pulso amplio y creciente.",
      "bpm": 90
    },
    {
      "id": "alegre",
      "nombre": "Alegre",
      "finalidad": "Melodía juguetona para el perfil divertido.",
      "bpm": 120
    },
    {
      "id": "elegante",
      "nombre": "Elegante",
      "finalidad": "Ritmo pausado y limpio para el perfil premium.",
      "bpm": 100
    },
    {
      "id": "propia",
      "nombre": "Pista propia",
      "finalidad": "La música subida por el usuario (con licencia comercial).",
      "bpm": 120
    },
    {
      "id": "ninguna",
      "nombre": "Sin música",
      "finalidad": "Solo efectos de sonido.",
      "bpm": 120
    }
  ],
  "sonidos": [
    {
      "id": "whoosh",
      "nombre": "Whoosh",
      "finalidad": "Acompaña transiciones y entradas rápidas."
    },
    {
      "id": "pop",
      "nombre": "Pop",
      "finalidad": "Aparición de un elemento (precio, etiqueta)."
    },
    {
      "id": "destello",
      "nombre": "Destello",
      "finalidad": "Brillo o revelado."
    },
    {
      "id": "tada",
      "nombre": "Tada",
      "finalidad": "Celebración en el cierre."
    },
    {
      "id": "impacto",
      "nombre": "Impacto",
      "finalidad": "Golpe grave en el gancho o el precio."
    },
    {
      "id": "clic",
      "nombre": "Clic",
      "finalidad": "Botón o llamado a la acción."
    },
    {
      "id": "subida",
      "nombre": "Subida",
      "finalidad": "Tensión creciente antes de un revelado."
    }
  ],
  "canalesCta": [
    {
      "id": "whatsapp",
      "nombre": "WhatsApp",
      "finalidad": "Usa el WhatsApp configurado en la identidad."
    },
    {
      "id": "telefono",
      "nombre": "Teléfono",
      "finalidad": "Usa el teléfono configurado."
    },
    {
      "id": "mensaje_directo",
      "nombre": "Mensaje directo",
      "finalidad": "Invita a escribir por la red social donde se publica."
    },
    {
      "id": "ninguno",
      "nombre": "Sin canal",
      "finalidad": "Solo el texto del llamado."
    }
  ],
  "perfiles": [
    {
      "id": "explosivo",
      "nombre": "Explosivo",
      "descripcion": "Ritmo rápido, cortes al golpe, colores saturados y mucho impacto.",
      "musica": "energica",
      "intensidad": 3,
      "transiciones": [
        "corte",
        "zoom",
        "destello",
        "barrido"
      ],
      "entradas": [
        "escala_rebote",
        "deslizar_lado",
        "revelado_mascara"
      ],
      "camaras": [
        "zoom_in",
        "parallax",
        "paneo_horizontal"
      ],
      "efectos": [
        "rayos",
        "explosion_comic",
        "lineas_velocidad",
        "destellos",
        "confeti"
      ],
      "animacionesTexto": [
        "rebote",
        "palabra_a_palabra"
      ]
    },
    {
      "id": "cinematico",
      "nombre": "Cinemático",
      "descripcion": "Movimientos de cámara lentos, luz y profundidad; tono de tráiler.",
      "musica": "cinematica",
      "intensidad": 2,
      "transiciones": [
        "fundido",
        "circular",
        "deslizar"
      ],
      "entradas": [
        "enfoque",
        "revelado_mascara",
        "aparecer"
      ],
      "camaras": [
        "zoom_in",
        "zoom_out",
        "parallax",
        "paneo_vertical"
      ],
      "efectos": [
        "luces_bokeh",
        "profundidad",
        "vineta",
        "brillo_barrido",
        "particulas"
      ],
      "animacionesTexto": [
        "mascara",
        "palabra_a_palabra"
      ]
    },
    {
      "id": "divertido",
      "nombre": "Divertido",
      "descripcion": "Rebotes, colores alegres y elementos juguetones.",
      "musica": "alegre",
      "intensidad": 3,
      "transiciones": [
        "deslizar",
        "circular",
        "zoom"
      ],
      "entradas": [
        "escala_rebote",
        "deslizar_arriba",
        "deslizar_lado"
      ],
      "camaras": [
        "zoom_in",
        "paneo_horizontal",
        "parallax"
      ],
      "efectos": [
        "confeti",
        "destellos",
        "particulas",
        "explosion_comic",
        "anillo_pulso"
      ],
      "animacionesTexto": [
        "rebote",
        "maquina"
      ]
    },
    {
      "id": "premium",
      "nombre": "Premium",
      "descripcion": "Composición limpia, mucho aire, brillos sutiles y tipografía elegante.",
      "musica": "elegante",
      "intensidad": 1,
      "transiciones": [
        "fundido",
        "deslizar"
      ],
      "entradas": [
        "aparecer",
        "enfoque",
        "revelado_mascara"
      ],
      "camaras": [
        "zoom_out",
        "estatica",
        "parallax"
      ],
      "efectos": [
        "brillo_barrido",
        "profundidad",
        "luces_bokeh",
        "vineta"
      ],
      "animacionesTexto": [
        "mascara",
        "aparecer"
      ]
    }
  ],
  "tipografias": [
    {
      "id": "jugueton",
      "nombre": "Juguetona",
      "finalidad": "Letra de caricatura para los perfiles enérgicos y redondeada para los sobrios (la original).",
      "llamativa": {
        "familia": "Luckiest Guy",
        "peso": 400,
        "anchoMayus": 0.5,
        "anchoMixto": 0.502,
        "paquete": "@fontsource/luckiest-guy"
      },
      "sobria": {
        "familia": "Baloo 2",
        "peso": 800,
        "anchoMayus": 0.527,
        "anchoMixto": 0.459,
        "paquete": "@fontsource/baloo-2"
      },
      "lectura": {
        "familia": "Baloo 2",
        "peso": 800,
        "anchoMayus": 0.527,
        "anchoMixto": 0.459,
        "paquete": "@fontsource/baloo-2"
      }
    },
    {
      "id": "redondeada",
      "nombre": "Redondeada",
      "finalidad": "Suave y amigable; buena para público infantil.",
      "llamativa": {
        "familia": "Fredoka",
        "peso": 700,
        "anchoMayus": 0.541,
        "anchoMixto": 0.455,
        "paquete": "@fontsource/fredoka"
      },
      "sobria": {
        "familia": "Fredoka",
        "peso": 700,
        "anchoMayus": 0.541,
        "anchoMixto": 0.455,
        "paquete": "@fontsource/fredoka"
      },
      "lectura": {
        "familia": "Fredoka",
        "peso": 700,
        "anchoMayus": 0.541,
        "anchoMixto": 0.455,
        "paquete": "@fontsource/fredoka"
      }
    },
    {
      "id": "impacto",
      "nombre": "Impacto",
      "finalidad": "Condensada tipo cartel, en mayúsculas; mucha presencia con textos cortos.",
      "llamativa": {
        "familia": "Bebas Neue",
        "peso": 400,
        "anchoMayus": 0.34,
        "anchoMixto": 0.34,
        "paquete": "@fontsource/bebas-neue"
      },
      "sobria": {
        "familia": "Bebas Neue",
        "peso": 400,
        "anchoMayus": 0.34,
        "anchoMixto": 0.34,
        "paquete": "@fontsource/bebas-neue"
      },
      "lectura": {
        "familia": "Montserrat",
        "peso": 800,
        "anchoMayus": 0.64,
        "anchoMixto": 0.539,
        "paquete": "@fontsource/montserrat"
      }
    },
    {
      "id": "moderna",
      "nombre": "Moderna",
      "finalidad": "Geométrica y limpia.",
      "llamativa": {
        "familia": "Montserrat",
        "peso": 800,
        "anchoMayus": 0.64,
        "anchoMixto": 0.539,
        "paquete": "@fontsource/montserrat"
      },
      "sobria": {
        "familia": "Montserrat",
        "peso": 800,
        "anchoMayus": 0.64,
        "anchoMixto": 0.539,
        "paquete": "@fontsource/montserrat"
      },
      "lectura": {
        "familia": "Montserrat",
        "peso": 800,
        "anchoMayus": 0.64,
        "anchoMixto": 0.539,
        "paquete": "@fontsource/montserrat"
      }
    },
    {
      "id": "elegante",
      "nombre": "Elegante",
      "finalidad": "Títulos con serifa clásica y textos geométricos.",
      "llamativa": {
        "familia": "Playfair Display",
        "peso": 800,
        "anchoMayus": 0.595,
        "anchoMixto": 0.468,
        "paquete": "@fontsource/playfair-display"
      },
      "sobria": {
        "familia": "Playfair Display",
        "peso": 800,
        "anchoMayus": 0.595,
        "anchoMixto": 0.468,
        "paquete": "@fontsource/playfair-display"
      },
      "lectura": {
        "familia": "Montserrat",
        "peso": 800,
        "anchoMayus": 0.64,
        "anchoMixto": 0.539,
        "paquete": "@fontsource/montserrat"
      }
    }
  ],
  "paletas": [
    {
      "id": "noche",
      "nombre": "Noche (original)",
      "fondo": "#06102E",
      "primario": "#16307A",
      "secundario": "#E63946",
      "acento": "#FFD60A",
      "texto": "#FFFFFF"
    },
    {
      "id": "caramelo",
      "nombre": "Caramelo",
      "fondo": "#4A1035",
      "primario": "#8E1F5E",
      "secundario": "#FF6B9A",
      "acento": "#FFD23F",
      "texto": "#FFFFFF"
    },
    {
      "id": "bosque",
      "nombre": "Bosque",
      "fondo": "#0B2E24",
      "primario": "#145A43",
      "secundario": "#2EC4B6",
      "acento": "#F9C74F",
      "texto": "#FFFFFF"
    },
    {
      "id": "oro",
      "nombre": "Negro y oro",
      "fondo": "#111111",
      "primario": "#2A2A2A",
      "secundario": "#8C6A2F",
      "acento": "#D4AF37",
      "texto": "#F5F0E6"
    },
    {
      "id": "claro",
      "nombre": "Claro",
      "fondo": "#FFF8EC",
      "primario": "#FFE1A8",
      "secundario": "#FF7A59",
      "acento": "#C1121F",
      "texto": "#1E1B2E"
    }
  ],
  "estilosCierre": [
    {
      "id": "logo_contactos",
      "nombre": "Logo y contactos",
      "finalidad": "Logo, título y un panel con los contactos configurados (el original)."
    },
    {
      "id": "tarjeta",
      "nombre": "Tarjeta",
      "finalidad": "Todo dentro de una tarjeta con el color principal: logo, nombre del negocio y contactos."
    },
    {
      "id": "minimalista",
      "nombre": "Minimalista",
      "finalidad": "Logo y nombre del negocio con mucho aire; solo el contacto principal."
    }
  ]
} as const;
