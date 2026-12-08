namespace ArsPrimera.Autorizaciones.Domain.Catalogos;

public sealed class TipoPrestador
{
    private TipoPrestador()
    {
    }

    public int Id { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }
}
