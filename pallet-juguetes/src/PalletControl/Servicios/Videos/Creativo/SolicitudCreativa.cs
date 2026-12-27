namespace PalletControl.Servicios.Videos.Creativo;

/// <summary>Lo que el usuario pide al motor creativo.</summary>
public record SolicitudCreativa(IReadOnlyList<string> ProductoIds, string Perfil, string TipoAnuncio, decimal DuracionSeg, bool MusicaPropia = false,
    Identidad.IdentidadVisual? Identidad = null);
