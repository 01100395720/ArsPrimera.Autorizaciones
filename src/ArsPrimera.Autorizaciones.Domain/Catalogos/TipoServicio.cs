namespace ArsPrimera.Autorizaciones.Domain.Catalogos;

public sealed class TipoServicio
{
    private TipoServicio()
    {
    }

    public int Id { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }
}
