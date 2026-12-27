/** Datos que envía el backend (Endpoints/VideosApi.cs › PropsVideo). Todo viene de la BD; aquí no se inventa nada. */
export type ProductoVideo = {
  id: string;
  nombre: string;
  categoria: string;
  /** Precio anunciado en MXN (precio de venta, o el promocional vigente cuando existe). */
  precio: number;
  /** Precio de comparación cuando la BD lo tiene: el anterior de una promoción o el de tiendas. */
  precioAnterior: number | null;
  /** «anterior» (promoción vigente) o «tiendas» (precio en México de referencia). */
  tipoPrecioAnterior: 'anterior' | 'tiendas' | null;
  /** URL temporal de la fotografía original del producto. */
  fotoUrl: string;
};

export type PropsVideo = {
  formato: string;
  /** Zonas seguras (px) que cada app tapa con su interfaz. */
  zonaSuperior: number;
  zonaInferior: number;
  modalidad: string;
  etiqueta: string | null;
  marca: {
    nombre: string;
    telefono: string;
    whatsApp: string;
    facebook: string;
    instagram: string;
    tikTok: string;
    logoUrl: string | null;
  };
  textos: { intro: string; cierreTitulo: string; cierreLinea1: string; cierreLinea2: string };
  audio: { musica: boolean; musicaUrl: string | null; volumenMusica: number; efectos: boolean };
  segundosPorProducto: number;
  productos: ProductoVideo[];
};

export type FormatoComposicion = { id: string; composicion: string; zonaSuperior: number; zonaInferior: number };

/** Igual que FormatosVideo.Todos en el backend. */
export const FORMATOS: FormatoComposicion[] = [
  { id: 'instagram_stories', composicion: 'InstagramStories', zonaSuperior: 250, zonaInferior: 340 },
  { id: 'instagram_reels', composicion: 'InstagramReels', zonaSuperior: 220, zonaInferior: 420 },
  { id: 'tiktok', composicion: 'TikTok', zonaSuperior: 200, zonaInferior: 480 },
  { id: 'facebook_reels', composicion: 'FacebookReels', zonaSuperior: 220, zonaInferior: 420 },
  { id: 'whatsapp_status', composicion: 'WhatsAppStatus', zonaSuperior: 200, zonaInferior: 300 },
];

export const ANCHO = 1080;
export const ALTO = 1920;
export const FPS = 30;
