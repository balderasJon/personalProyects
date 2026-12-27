// Tipo mínimo de react-dom/client (solo lo que usa el reproductor), para no agregar @types/react-dom como dependencia.
declare module 'react-dom/client' {
  import type { ReactNode } from 'react';
  export type Root = { render(children: ReactNode): void; unmount(): void };
  export function createRoot(contenedor: Element | DocumentFragment): Root;
}
