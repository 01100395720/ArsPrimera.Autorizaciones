using ArsPrimera.Autorizaciones.Domain.Autorizaciones;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;

public sealed record AutorizacionResumenDto
{
    public long Id { get; init; }

    public string NumeroAutorizacion { get; init; } = string.Empty;

    public DateOnly FechaServicio { get; init; }

    public EstadoAutorizacion Estado { get; init; }

    public int AfiliadoId { get; init; }

    public string AfiliadoNombre { get; init; } = string.Empty;

    public int PrestadorId { get; init; }

    public string PrestadorNombre { get; init; } = string.Empty;

    public decimal MontoReclamadoTotal { get; init; }

    public decimal MontoArsTotal { get; init; }

    public decimal MontoAfiliadoTotal { get; init; }
}
