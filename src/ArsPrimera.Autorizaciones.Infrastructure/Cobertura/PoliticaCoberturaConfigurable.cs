using System.ComponentModel.DataAnnotations;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using Microsoft.Extensions.Options;

namespace ArsPrimera.Autorizaciones.Infrastructure.Cobertura;

/// <summary>
/// Regla de distribución de montos. Hoy es 70 % ARS / 30 % afiliado para todos los servicios,
/// pero se puede cambiar (globalmente o por tipo de servicio) desde configuración sin tocar código.
/// Si la regla llegara a depender del plan o del contratante, basta otra implementación de
/// <see cref="IPoliticaCobertura"/>.
/// </summary>
public sealed class OpcionesCobertura
{
    public const string Seccion = "Cobertura";

    [Range(0, 100)]
    public decimal PorcentajeArsPorDefecto { get; set; } = 70m;

    /// <summary>Porcentaje ARS por Id de tipo de servicio; tiene prioridad sobre el valor por defecto.</summary>
    public Dictionary<int, decimal> PorcentajeArsPorTipoServicio { get; init; } = [];
}

internal sealed class PoliticaCoberturaConfigurable(IOptionsMonitor<OpcionesCobertura> opciones) : IPoliticaCobertura
{
    public decimal ObtenerPorcentajeArs(int tipoServicioId)
    {
        var actuales = opciones.CurrentValue;

        return actuales.PorcentajeArsPorTipoServicio.TryGetValue(tipoServicioId, out var porcentaje)
            ? porcentaje
            : actuales.PorcentajeArsPorDefecto;
    }
}

internal sealed class ValidadorOpcionesCobertura : IValidateOptions<OpcionesCobertura>
{
    public ValidateOptionsResult Validate(string? name, OpcionesCobertura options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var invalidos = options.PorcentajeArsPorTipoServicio
            .Where(p => p.Value is < 0 or > 100)
            .Select(p => p.Key)
            .ToList();

        return invalidos.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Porcentajes fuera de rango (0-100) para los tipos de servicio: {string.Join(", ", invalidos)}.");
    }
}
