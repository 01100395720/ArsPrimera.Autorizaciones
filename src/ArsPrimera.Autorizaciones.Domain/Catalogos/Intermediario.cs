namespace ArsPrimera.Autorizaciones.Domain.Catalogos;

public sealed class Intermediario
{
    private Intermediario()
    {
    }

    public int Id { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public string? Rnc { get; private set; }

    public bool Activo { get; private set; }
}
