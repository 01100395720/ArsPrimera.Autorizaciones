namespace ArsPrimera.Autorizaciones.Application.Comun;

/// <summary>Conversión entre el rowversion de SQL Server y la representación que viaja en el ETag.</summary>
public static class VersionRegistro
{
    private const int LongitudRowVersion = 8;

    public static string ATexto(byte[] version) => Convert.ToBase64String(version);

    public static bool EsValida(string? texto) => IntentarConvertir(texto, out _);

    public static bool IntentarConvertir(string? texto, out byte[] version)
    {
        version = [];

        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        Span<byte> buffer = stackalloc byte[LongitudRowVersion];

        if (!Convert.TryFromBase64String(texto, buffer, out var escritos) || escritos != LongitudRowVersion)
        {
            return false;
        }

        version = buffer.ToArray();
        return true;
    }

    public static byte[] Convertir(string texto) =>
        IntentarConvertir(texto, out var version)
            ? version
            : throw new FormatException("La versión del registro no tiene un formato válido.");
}
