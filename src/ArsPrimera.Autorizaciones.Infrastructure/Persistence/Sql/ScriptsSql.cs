using System.Reflection;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;

/// <summary>
/// Acceso a los scripts de procedimientos almacenados incrustados en el ensamblado.
/// Los scripts usan CREATE OR ALTER, por lo que se pueden volver a ejecutar sin efectos secundarios.
/// </summary>
public static class ScriptsSql
{
    private const string Prefijo = "ArsPrimera.Autorizaciones.Infrastructure.Persistence.Scripts.";

    private static readonly Assembly Ensamblado = typeof(ScriptsSql).Assembly;

    /// <summary>Nombres de los scripts, en el orden en que deben ejecutarse.</summary>
    public static IReadOnlyList<string> Nombres { get; } =
        Ensamblado.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefijo, StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.Ordinal))
            .Select(n => n[Prefijo.Length..])
            .Order(StringComparer.Ordinal)
            .ToList();

    public static string Leer(string nombre)
    {
        using var stream = Ensamblado.GetManifestResourceStream(Prefijo + nombre)
            ?? throw new InvalidOperationException($"No se encontró el script incrustado '{nombre}'.");
        using var lector = new StreamReader(stream);
        return lector.ReadToEnd();
    }

    public static IEnumerable<string> LeerTodos() => Nombres.Select(Leer);
}
