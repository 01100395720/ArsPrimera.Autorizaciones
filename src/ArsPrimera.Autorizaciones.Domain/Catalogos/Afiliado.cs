namespace ArsPrimera.Autorizaciones.Domain.Catalogos;

public sealed class Afiliado
{
    private Afiliado()
    {
    }

    public int Id { get; private set; }

    public string NumeroAfiliado { get; private set; } = string.Empty;

    public string Cedula { get; private set; } = string.Empty;

    public string Nombres { get; private set; } = string.Empty;

    public string Apellidos { get; private set; } = string.Empty;

    public DateOnly FechaNacimiento { get; private set; }

    public int ContratanteId { get; private set; }

    public bool Activo { get; private set; }
}
