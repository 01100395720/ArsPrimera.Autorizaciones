using ArsPrimera.Autorizaciones.Domain.Comun;

namespace ArsPrimera.Autorizaciones.Domain.Autorizaciones;

public sealed class Autorizacion
{
    private readonly List<AutorizacionDetalle> _detalles = [];

    private Autorizacion()
    {
    }

    public long Id { get; private set; }

    public string NumeroAutorizacion { get; private set; } = string.Empty;

    public int AfiliadoId { get; private set; }

    public int PrestadorId { get; private set; }

    public DateOnly FechaServicio { get; private set; }

    public string? Observaciones { get; private set; }

    public EstadoAutorizacion Estado { get; private set; }

    public decimal MontoReclamadoTotal { get; private set; }

    public decimal MontoArsTotal { get; private set; }

    public decimal MontoAfiliadoTotal { get; private set; }

    public DateTime FechaCreacion { get; private set; }

    public string CreadoPor { get; private set; } = string.Empty;

    public DateTime? FechaModificacion { get; private set; }

    public string? ModificadoPor { get; private set; }

    public DateTime? FechaInactivacion { get; private set; }

    public string? InactivadoPor { get; private set; }

    public string? MotivoInactivacion { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<AutorizacionDetalle> Detalles => _detalles.AsReadOnly();

    public static Autorizacion Crear(
        int afiliadoId,
        int prestadorId,
        DateOnly fechaServicio,
        string? observaciones,
        ServiciosAutorizacion servicios,
        string usuario)
    {
        ArgumentNullException.ThrowIfNull(servicios);

        if (afiliadoId <= 0)
        {
            throw new ReglaNegocioException("El afiliado es requerido.");
        }

        if (prestadorId <= 0)
        {
            throw new ReglaNegocioException("El prestador es requerido.");
        }

        if (string.IsNullOrWhiteSpace(usuario))
        {
            throw new ReglaNegocioException("No se pudo identificar el usuario que registra la autorización.");
        }

        var autorizacion = new Autorizacion
        {
            AfiliadoId = afiliadoId,
            PrestadorId = prestadorId,
            FechaServicio = fechaServicio,
            Observaciones = string.IsNullOrWhiteSpace(observaciones) ? null : observaciones.Trim(),
            Estado = EstadoAutorizacion.Activa,
            MontoReclamadoTotal = servicios.MontoReclamadoTotal,
            MontoArsTotal = servicios.MontoArsTotal,
            MontoAfiliadoTotal = servicios.MontoAfiliadoTotal,
            CreadoPor = usuario
        };

        autorizacion._detalles.AddRange(servicios.Detalles);

        return autorizacion;
    }
}
