namespace ArsPrimera.Autorizaciones.Domain.Autorizaciones;

public sealed class AutorizacionDetalle
{
    private AutorizacionDetalle()
    {
    }

    internal AutorizacionDetalle(int tipoServicioId, string? descripcion, DistribucionMonto distribucion)
    {
        TipoServicioId = tipoServicioId;
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        MontoReclamado = distribucion.MontoReclamado;
        PorcentajeCobertura = distribucion.PorcentajeArs;
        MontoArs = distribucion.MontoArs;
        MontoAfiliado = distribucion.MontoAfiliado;
    }

    public long Id { get; private set; }

    public long AutorizacionId { get; private set; }

    public int TipoServicioId { get; private set; }

    public string? Descripcion { get; private set; }

    public decimal MontoReclamado { get; private set; }

    public decimal PorcentajeCobertura { get; private set; }

    public decimal MontoArs { get; private set; }

    public decimal MontoAfiliado { get; private set; }
}
