namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;

/// <summary>Datos comunes a la creación y la actualización de una autorización.</summary>
public interface IDatosAutorizacion
{
    int PrestadorId { get; }

    DateOnly FechaServicio { get; }

    string? Observaciones { get; }

    IReadOnlyList<ServicioRequest> Servicios { get; }
}
