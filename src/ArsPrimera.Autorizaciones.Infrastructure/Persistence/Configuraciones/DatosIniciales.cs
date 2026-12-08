namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Configuraciones;

/// <summary>
/// Datos iniciales de catálogos para demostración. Todos los nombres, cédulas y RNC son ficticios.
/// Los identificadores son fijos para que las migraciones sean deterministas.
/// </summary>
internal static class DatosIniciales
{
    public static readonly object[] TiposPrestadores =
    [
        new { Id = 1, Codigo = "MED", Nombre = "Médico", Activo = true },
        new { Id = 2, Codigo = "FAR", Nombre = "Farmacia", Activo = true },
        new { Id = 3, Codigo = "CLI", Nombre = "Clínica", Activo = true },
        new { Id = 4, Codigo = "LAB", Nombre = "Laboratorio", Activo = true }
    ];

    public static readonly object[] TiposServicios =
    [
        new { Id = 1, Codigo = "CON", Nombre = "Consulta", Activo = true },
        new { Id = 2, Codigo = "EME", Nombre = "Emergencia", Activo = true },
        new { Id = 3, Codigo = "HOS", Nombre = "Hospitalización", Activo = true },
        new { Id = 4, Codigo = "LAB", Nombre = "Laboratorio", Activo = true },
        new { Id = 5, Codigo = "IMG", Nombre = "Imágenes", Activo = true }
    ];

    public static readonly object[] Intermediarios =
    [
        new { Id = 1, Codigo = "INT-001", Nombre = "Corredora de Seguros Alfa", Rnc = (string?)"101000001", Activo = true },
        new { Id = 2, Codigo = "INT-002", Nombre = "Beta Asesores de Salud", Rnc = (string?)"101000002", Activo = true },
        new { Id = 3, Codigo = "INT-003", Nombre = "Gamma Intermediarios (inactivo)", Rnc = (string?)null, Activo = false }
    ];

    public static readonly object[] Contratantes =
    [
        new { Id = 1, Codigo = "CTR-001", Nombre = "Industrias del Caribe SRL", Rnc = "130000001", IntermediarioId = (int?)1, Activo = true },
        new { Id = 2, Codigo = "CTR-002", Nombre = "Comercial Las Palmas SA", Rnc = "130000002", IntermediarioId = (int?)2, Activo = true },
        new { Id = 3, Codigo = "CTR-003", Nombre = "Servicios Técnicos del Este", Rnc = "130000003", IntermediarioId = (int?)null, Activo = true },
        new { Id = 4, Codigo = "CTR-004", Nombre = "Constructora Horizonte (inactiva)", Rnc = "130000004", IntermediarioId = (int?)1, Activo = false }
    ];

    public static readonly object[] Afiliados =
    [
        Afiliado(1, "AF-0000001", "00000000001", "Ana María", "Pérez Gómez", new DateOnly(1985, 4, 12), 1, true),
        Afiliado(2, "AF-0000002", "00000000002", "Carlos", "Rodríguez Díaz", new DateOnly(1978, 9, 3), 1, true),
        Afiliado(3, "AF-0000003", "00000000003", "Lucía", "Martínez Peña", new DateOnly(1992, 1, 25), 2, true),
        Afiliado(4, "AF-0000004", "00000000004", "Pedro", "Sánchez Reyes", new DateOnly(1965, 11, 30), 2, true),
        Afiliado(5, "AF-0000005", "00000000005", "Marta", "Fernández Cruz", new DateOnly(2001, 6, 18), 3, true),
        Afiliado(6, "AF-0000006", "00000000006", "Jorge", "Ramírez Castillo", new DateOnly(1970, 2, 7), 3, true),
        Afiliado(7, "AF-0000007", "00000000007", "Elena", "Torres Medina", new DateOnly(1988, 8, 21), 1, true),
        Afiliado(8, "AF-0000008", "00000000008", "Luis", "Herrera Vargas", new DateOnly(1959, 12, 2), 2, true),
        Afiliado(9, "AF-0000009", "00000000009", "Sofía", "Núñez Rosario", new DateOnly(1995, 3, 14), 3, true),
        Afiliado(10, "AF-0000010", "00000000010", "Ramón", "Jiménez Mora (inactivo)", new DateOnly(1980, 5, 9), 4, false)
    ];

    public static readonly object[] Prestadores =
    [
        new { Id = 1, Codigo = "PRE-001", Nombre = "Dra. Carmen Valdez - Medicina Interna", Rnc = (string?)null, TipoPrestadorId = 1, Activo = true },
        new { Id = 2, Codigo = "PRE-002", Nombre = "Dr. Andrés Polanco - Pediatría", Rnc = (string?)null, TipoPrestadorId = 1, Activo = true },
        new { Id = 3, Codigo = "PRE-003", Nombre = "Farmacia Salud Total", Rnc = (string?)"102000001", TipoPrestadorId = 2, Activo = true },
        new { Id = 4, Codigo = "PRE-004", Nombre = "Farmacia del Pueblo", Rnc = (string?)"102000002", TipoPrestadorId = 2, Activo = true },
        new { Id = 5, Codigo = "PRE-005", Nombre = "Clínica Central", Rnc = (string?)"102000003", TipoPrestadorId = 3, Activo = true },
        new { Id = 6, Codigo = "PRE-006", Nombre = "Centro Médico del Norte", Rnc = (string?)"102000004", TipoPrestadorId = 3, Activo = true },
        new { Id = 7, Codigo = "PRE-007", Nombre = "Laboratorio Clínico Referencia", Rnc = (string?)"102000005", TipoPrestadorId = 4, Activo = true },
        new { Id = 8, Codigo = "PRE-008", Nombre = "Laboratorio Diagnóstico (inactivo)", Rnc = (string?)"102000006", TipoPrestadorId = 4, Activo = false }
    ];

    private static object Afiliado(
        int id,
        string numero,
        string cedula,
        string nombres,
        string apellidos,
        DateOnly fechaNacimiento,
        int contratanteId,
        bool activo) =>
        new
        {
            Id = id,
            NumeroAfiliado = numero,
            Cedula = cedula,
            Nombres = nombres,
            Apellidos = apellidos,
            FechaNacimiento = fechaNacimiento,
            ContratanteId = contratanteId,
            Activo = activo
        };
}
