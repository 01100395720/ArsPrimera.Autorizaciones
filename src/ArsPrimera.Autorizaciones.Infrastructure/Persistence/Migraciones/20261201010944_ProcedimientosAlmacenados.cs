using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Migraciones;

/// <summary>
/// Despliega el tipo tabla y los procedimientos almacenados incrustados en Persistence/Scripts.
/// Los scripts usan CREATE OR ALTER: cuando se modifique un procedimiento, basta con una nueva
/// migración que vuelva a ejecutar el script correspondiente.
/// </summary>
[DbContext(typeof(AutorizacionesDbContext))]
[Migration("20261201010944_ProcedimientosAlmacenados")]
public sealed class ProcedimientosAlmacenados : Migration
{
    private static readonly string[] Procedimientos =
    [
        "usp_Outbox_RegistrarResultado",
        "usp_Outbox_Reservar",
        "usp_Catalogo_Listar",
        "usp_Autorizacion_Listar",
        "usp_Autorizacion_Obtener",
        "usp_Autorizacion_Inactivar",
        "usp_Autorizacion_Actualizar",
        "usp_Autorizacion_Crear",
        "usp_Outbox_Registrar",
        "usp_Autorizacion_ValidarReferencias"
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        foreach (var script in ScriptsSql.LeerTodos())
        {
            migrationBuilder.Sql(script);
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);

        foreach (var procedimiento in Procedimientos)
        {
            migrationBuilder.Sql($"DROP PROCEDURE IF EXISTS dbo.{procedimiento};");
        }

        migrationBuilder.Sql("DROP TYPE IF EXISTS dbo.ServicioAutorizacionTipo;");
    }
}
