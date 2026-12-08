namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;

public sealed record ServicioRequest(int TipoServicioId, decimal MontoReclamado, string? Descripcion);
