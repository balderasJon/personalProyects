using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;

namespace PalletControl.Servicios.Videos.Creativo;

/// <summary>Respuesta del modelo: el JSON (ya con la forma del esquema) o el motivo por el que no hay respuesta útil.</summary>
public record RespuestaModelo(string? Json, string? Problema);

/// <summary>Abstracción del modelo de lenguaje (permite probar el motor creativo sin red).</summary>
public interface IModeloCreativo
{
    /// <summary>true si hay credenciales configuradas y el uso de Claude está habilitado.</summary>
    bool Disponible { get; }
    string Modelo { get; }
    Task<RespuestaModelo> GenerarAsync(string sistema, string usuario, JsonObject esquema, CancellationToken ct);
}

/// <summary>
/// Cliente de Claude con el SDK oficial de Anthropic. Usa salida estructurada (output_config.format con el esquema del
/// storyboard): la respuesta es JSON con la forma del esquema, nunca texto libre ni código.
/// Credenciales (nunca en el repositorio), en este orden:
///   · Videos:Claude:ApiKey (user-secrets del equipo), o
///   · lo que el SDK resuelve por sí mismo: ANTHROPIC_API_KEY, ANTHROPIC_AUTH_TOKEN o el perfil de «ant auth login».
/// El SDK reintenta automáticamente los errores transitorios (429, 5xx, 529 sobrecarga).
/// </summary>
public sealed class ModeloClaude : IModeloCreativo
{
    /// <summary>Modelo predeterminado. Se puede cambiar con Videos:Claude:Modelo.</summary>
    public const string ModeloPredeterminado = "claude-opus-5-6";

    private readonly ILogger<ModeloClaude> log;
    private readonly string? apiKey;
    private readonly Lazy<AnthropicClient> cliente;

    public ModeloClaude(IConfiguration cfg, ILogger<ModeloClaude> log)
    {
        this.log = log;
        Modelo = cfg["Videos:Claude:Modelo"] is { Length: > 0 } m ? m : ModeloPredeterminado;
        Esfuerzo = cfg["Videos:Claude:Esfuerzo"] is { Length: > 0 } e ? e : "medium";
        apiKey = cfg["Videos:Claude:ApiKey"] is { Length: > 0 } k ? k : null;
        var habilitado = !string.Equals(cfg["Videos:Claude:Habilitado"], "false", StringComparison.OrdinalIgnoreCase);
        Disponible = habilitado && (apiKey is not null || CredencialesDelEntorno());
        cliente = new(() => apiKey is null
            ? new AnthropicClient { Timeout = TimeSpan.FromMinutes(4) }
            : new AnthropicClient { ApiKey = apiKey, Timeout = TimeSpan.FromMinutes(4) });
    }

    public bool Disponible { get; }
    public string Modelo { get; }
    public string Esfuerzo { get; }

    /// <summary>¿Hay credenciales que el SDK puede usar? (variables de entorno o perfil de «ant auth login»).</summary>
    private static bool CredencialesDelEntorno()
    {
        foreach (var v in new[] { "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_PROFILE" })
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(v))) return true;
        var dirConfig = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } x ? x
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        return Directory.Exists(Path.Combine(dirConfig, "anthropic"));
    }

    public async Task<RespuestaModelo> GenerarAsync(string sistema, string usuario, JsonObject esquema, CancellationToken ct)
    {
        if (!Disponible) return new(null, "Claude no está configurado.");
        var formato = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(esquema.ToJsonString())!;
        try
        {
            var r = await cliente.Value.Beta.Messages.Create(new MessageCreateParams
            {
                Model = Modelo,
                MaxTokens = 32000,
                // Si un filtro de seguridad rechaza la solicitud, el servidor la reintenta con el modelo recomendado.
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default(),
                System = sistema,
                OutputConfig = new BetaOutputConfig
                {
                    Effort = Esfuerzo switch { "low" => Effort.Low, "high" => Effort.High, "max" => Effort.Max, _ => Effort.Medium },
                    Format = new BetaJsonOutputFormat { Schema = formato },
                },
                Messages = [new BetaUserMessageParam { Content = usuario }],
            }, ct);

            var motivo = r.StopReason?.Raw();
            log.LogInformation("Claude ({Modelo}): stop={Stop}, entrada={In}, salida={Out}", Modelo, motivo, r.Usage.InputTokens, r.Usage.OutputTokens);
            if (motivo != "end_turn")
                return new(null, motivo switch
                {
                    "refusal" => "Claude no generó la propuesta (filtro de seguridad).",
                    "max_tokens" => "La respuesta de Claude quedó incompleta.",
                    "schema_enforcement_failed" => "La respuesta de Claude no cumplió el formato del storyboard.",
                    _ => $"Claude terminó sin respuesta útil ({motivo}).",
                });
            // El JSON está en el último bloque de texto (los anteriores pueden ser de razonamiento).
            var texto = r.Content.Select(b => b.TryPickText(out var t) ? t.Text : null).LastOrDefault(t => t is not null);
            return texto is null ? new(null, "Claude respondió sin contenido.") : new(texto, null);
        }
        catch (OperationCanceledException) { throw; }
        catch (AnthropicUnauthorizedException) { return Fallo("La clave de Claude no es válida o no tiene permiso."); }
        catch (AnthropicRateLimitException) { return Fallo("Claude está saturado por ahora (límite de solicitudes). Intenta en unos minutos."); }
        catch (AnthropicBadRequestException e) { return Fallo("Claude rechazó la solicitud: " + e.Message); }
        catch (Anthropic5xxException) { return Fallo("El servicio de Claude no está disponible en este momento."); }
        catch (AnthropicServiceException e) { return Fallo("Error del servicio de Claude: " + e.Message); }
        catch (AnthropicIOException) { return Fallo("No hay conexión con el servicio de Claude."); }

        RespuestaModelo Fallo(string m) { log.LogWarning("Claude: {Mensaje}", m); return new(null, m); }
    }
}
