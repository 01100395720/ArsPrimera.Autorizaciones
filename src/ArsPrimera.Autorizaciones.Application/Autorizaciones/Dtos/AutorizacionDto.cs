using ArsPrimera.Autorizaciones.Domain.Autorizaciones;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;

public sealed record AutorizacionDto
{
    public long Id { get; init; }

    public string NumeroAutorizacion { get; init; } = string.Empty;

    public EstadoAutorizacion Estado { get; init; }

    public int AfiliadoId { get; init; }

    public string AfiliadoNombre { get; init; } = string.Empty;

    public int PrestadorId { get; init; }

    public string PrestadorNombre { get; init; } = string.Empty;

    public DateOnly FechaServicio { get; init; }

    public string? Observaciones { get; init; }

    public decimal MontoReclamadoTotal { get; init; }

    public decimal MontoArsTotal { get; init; }

    public decimal MontoAfiliadoTotal { get; init; }

    public DateTime FechaCreacion { get; init; }

    public string CreadoPor { get; init; } = string.Empty;

    public DateTime? FechaModificacion { get; init; }

    public string? ModificadoPor { get; init; }

    public DateTime? FechaInactivacion { get; init; }

    public string? InactivadoPor { get; init; }

    public string? MotivoInactivacion { get; init; }

    /// <summary>Versión del registro. Se devuelve también en el header ETag.</summary>
    public string Version { get; init; } = string.Empty;

    public IReadOnlyList<ServicioAutorizadoDto> Servicios { get; init; } = [];
}

public sealed record ServicioAutorizadoDto
{
    public long Id { get; init; }

    public int TipoServicioId { get; init; }

    public string TipoServicioNombre { get; init; } = string.Empty;

    public string? Descripcion { get; init; }

    public decimal MontoReclamado { get; init; }

    public decimal PorcentajeCobertura { get; init; }

    public decimal MontoArs { get; init; }

    public decimal MontoAfiliado { get; init; }
}
