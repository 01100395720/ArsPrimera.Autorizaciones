using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "SecuenciaAutorizacion");

            migrationBuilder.CreateTable(
                name: "Intermediarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Rnc = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Intermediarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMensajes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoEvento = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    FechaProcesado = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    BloqueadoHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UltimoError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMensajes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TiposPrestadores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposPrestadores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TiposServicios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposServicios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Contratantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Rnc = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: false),
                    IntermediarioId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contratantes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contratantes_Intermediarios_IntermediarioId",
                        column: x => x.IntermediarioId,
                        principalTable: "Intermediarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Prestadores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Rnc = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: true),
                    TipoPrestadorId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prestadores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Prestadores_TiposPrestadores_TipoPrestadorId",
                        column: x => x.TipoPrestadorId,
                        principalTable: "TiposPrestadores",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Afiliados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NumeroAfiliado = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Cedula = table.Column<string>(type: "char(11)", unicode: false, fixedLength: true, maxLength: 11, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FechaNacimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    ContratanteId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Afiliados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Afiliados_Contratantes_ContratanteId",
                        column: x => x.ContratanteId,
                        principalTable: "Contratantes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Autorizaciones",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroAutorizacion = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    AfiliadoId = table.Column<int>(type: "int", nullable: false),
                    PrestadorId = table.Column<int>(type: "int", nullable: false),
                    FechaServicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    MontoReclamadoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MontoArsTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MontoAfiliadoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreadoPor = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    FechaInactivacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InactivadoPor = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    MotivoInactivacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    HashSolicitud = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Autorizaciones", x => x.Id);
                    table.CheckConstraint("CK_Autorizaciones_Estado", "[Estado] IN (1, 2)");
                    table.CheckConstraint("CK_Autorizaciones_Inactivacion", "([Estado] = 1 AND [FechaInactivacion] IS NULL) OR ([Estado] = 2 AND [FechaInactivacion] IS NOT NULL)");
                    table.CheckConstraint("CK_Autorizaciones_Montos", "[MontoReclamadoTotal] > 0 AND [MontoArsTotal] >= 0 AND [MontoAfiliadoTotal] >= 0 AND [MontoArsTotal] + [MontoAfiliadoTotal] = [MontoReclamadoTotal]");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Afiliados_AfiliadoId",
                        column: x => x.AfiliadoId,
                        principalTable: "Afiliados",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Autorizaciones_Prestadores_PrestadorId",
                        column: x => x.PrestadorId,
                        principalTable: "Prestadores",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AutorizacionesDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AutorizacionId = table.Column<long>(type: "bigint", nullable: false),
                    TipoServicioId = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    MontoReclamado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PorcentajeCobertura = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MontoArs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MontoAfiliado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutorizacionesDetalle", x => x.Id);
                    table.CheckConstraint("CK_AutorizacionesDetalle_Distribucion", "[MontoArs] >= 0 AND [MontoAfiliado] >= 0 AND [MontoArs] + [MontoAfiliado] = [MontoReclamado]");
                    table.CheckConstraint("CK_AutorizacionesDetalle_MontoReclamado", "[MontoReclamado] > 0");
                    table.CheckConstraint("CK_AutorizacionesDetalle_Porcentaje", "[PorcentajeCobertura] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_AutorizacionesDetalle_Autorizaciones_AutorizacionId",
                        column: x => x.AutorizacionId,
                        principalTable: "Autorizaciones",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AutorizacionesDetalle_TiposServicios_TipoServicioId",
                        column: x => x.TipoServicioId,
                        principalTable: "TiposServicios",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                table: "Contratantes",
                columns: new[] { "Id", "Activo", "Codigo", "IntermediarioId", "Nombre", "Rnc" },
                values: new object[] { 3, true, "CTR-003", null, "Servicios Técnicos del Este", "130000003" });

            migrationBuilder.InsertData(
                table: "Intermediarios",
                columns: new[] { "Id", "Activo", "Codigo", "Nombre", "Rnc" },
                values: new object[,]
                {
                    { 1, true, "INT-001", "Corredora de Seguros Alfa", "101000001" },
                    { 2, true, "INT-002", "Beta Asesores de Salud", "101000002" },
                    { 3, false, "INT-003", "Gamma Intermediarios (inactivo)", null }
                });

            migrationBuilder.InsertData(
                table: "TiposPrestadores",
                columns: new[] { "Id", "Activo", "Codigo", "Nombre" },
                values: new object[,]
                {
                    { 1, true, "MED", "Médico" },
                    { 2, true, "FAR", "Farmacia" },
                    { 3, true, "CLI", "Clínica" },
                    { 4, true, "LAB", "Laboratorio" }
                });

            migrationBuilder.InsertData(
                table: "TiposServicios",
                columns: new[] { "Id", "Activo", "Codigo", "Nombre" },
                values: new object[,]
                {
                    { 1, true, "CON", "Consulta" },
                    { 2, true, "EME", "Emergencia" },
                    { 3, true, "HOS", "Hospitalización" },
                    { 4, true, "LAB", "Laboratorio" },
                    { 5, true, "IMG", "Imágenes" }
                });

            migrationBuilder.InsertData(
                table: "Afiliados",
                columns: new[] { "Id", "Activo", "Apellidos", "Cedula", "ContratanteId", "FechaNacimiento", "Nombres", "NumeroAfiliado" },
                values: new object[,]
                {
                    { 5, true, "Fernández Cruz", "00000000005", 3, new DateOnly(2001, 6, 18), "Marta", "AF-0000005" },
                    { 6, true, "Ramírez Castillo", "00000000006", 3, new DateOnly(1970, 2, 7), "Jorge", "AF-0000006" },
                    { 9, true, "Núñez Rosario", "00000000009", 3, new DateOnly(1995, 3, 14), "Sofía", "AF-0000009" }
                });

            migrationBuilder.InsertData(
                table: "Contratantes",
                columns: new[] { "Id", "Activo", "Codigo", "IntermediarioId", "Nombre", "Rnc" },
                values: new object[,]
                {
                    { 1, true, "CTR-001", 1, "Industrias del Caribe SRL", "130000001" },
                    { 2, true, "CTR-002", 2, "Comercial Las Palmas SA", "130000002" },
                    { 4, false, "CTR-004", 1, "Constructora Horizonte (inactiva)", "130000004" }
                });

            migrationBuilder.InsertData(
                table: "Prestadores",
                columns: new[] { "Id", "Activo", "Codigo", "Nombre", "Rnc", "TipoPrestadorId" },
                values: new object[,]
                {
                    { 1, true, "PRE-001", "Dra. Carmen Valdez - Medicina Interna", null, 1 },
                    { 2, true, "PRE-002", "Dr. Andrés Polanco - Pediatría", null, 1 },
                    { 3, true, "PRE-003", "Farmacia Salud Total", "102000001", 2 },
                    { 4, true, "PRE-004", "Farmacia del Pueblo", "102000002", 2 },
                    { 5, true, "PRE-005", "Clínica Central", "102000003", 3 },
                    { 6, true, "PRE-006", "Centro Médico del Norte", "102000004", 3 },
                    { 7, true, "PRE-007", "Laboratorio Clínico Referencia", "102000005", 4 },
                    { 8, false, "PRE-008", "Laboratorio Diagnóstico (inactivo)", "102000006", 4 }
                });

            migrationBuilder.InsertData(
                table: "Afiliados",
                columns: new[] { "Id", "Activo", "Apellidos", "Cedula", "ContratanteId", "FechaNacimiento", "Nombres", "NumeroAfiliado" },
                values: new object[,]
                {
                    { 1, true, "Pérez Gómez", "00000000001", 1, new DateOnly(1985, 4, 12), "Ana María", "AF-0000001" },
                    { 2, true, "Rodríguez Díaz", "00000000002", 1, new DateOnly(1978, 9, 3), "Carlos", "AF-0000002" },
                    { 3, true, "Martínez Peña", "00000000003", 2, new DateOnly(1992, 1, 25), "Lucía", "AF-0000003" },
                    { 4, true, "Sánchez Reyes", "00000000004", 2, new DateOnly(1965, 11, 30), "Pedro", "AF-0000004" },
                    { 7, true, "Torres Medina", "00000000007", 1, new DateOnly(1988, 8, 21), "Elena", "AF-0000007" },
                    { 8, true, "Herrera Vargas", "00000000008", 2, new DateOnly(1959, 12, 2), "Luis", "AF-0000008" },
                    { 10, false, "Jiménez Mora (inactivo)", "00000000010", 4, new DateOnly(1980, 5, 9), "Ramón", "AF-0000010" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Afiliados_Cedula",
                table: "Afiliados",
                column: "Cedula",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Afiliados_ContratanteId",
                table: "Afiliados",
                column: "ContratanteId");

            migrationBuilder.CreateIndex(
                name: "IX_Afiliados_NumeroAfiliado",
                table: "Afiliados",
                column: "NumeroAfiliado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_AfiliadoId_FechaServicio",
                table: "Autorizaciones",
                columns: new[] { "AfiliadoId", "FechaServicio" });

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_Estado_FechaServicio",
                table: "Autorizaciones",
                columns: new[] { "Estado", "FechaServicio" });

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_FechaServicio",
                table: "Autorizaciones",
                columns: new[] { "FechaServicio", "Id" },
                descending: new bool[0])
                .Annotation("SqlServer:Include", new[] { "NumeroAutorizacion", "Estado", "AfiliadoId", "PrestadorId", "MontoReclamadoTotal", "MontoArsTotal", "MontoAfiliadoTotal" });

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_IdempotencyKey",
                table: "Autorizaciones",
                column: "IdempotencyKey",
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_NumeroAutorizacion",
                table: "Autorizaciones",
                column: "NumeroAutorizacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Autorizaciones_PrestadorId_FechaServicio",
                table: "Autorizaciones",
                columns: new[] { "PrestadorId", "FechaServicio" });

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionesDetalle_AutorizacionId",
                table: "AutorizacionesDetalle",
                column: "AutorizacionId");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionesDetalle_TipoServicioId",
                table: "AutorizacionesDetalle",
                column: "TipoServicioId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratantes_Codigo",
                table: "Contratantes",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contratantes_IntermediarioId",
                table: "Contratantes",
                column: "IntermediarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratantes_Rnc",
                table: "Contratantes",
                column: "Rnc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Intermediarios_Codigo",
                table: "Intermediarios",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMensajes_Pendientes",
                table: "OutboxMensajes",
                column: "Id",
                filter: "[FechaProcesado] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Prestadores_Codigo",
                table: "Prestadores",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prestadores_TipoPrestadorId",
                table: "Prestadores",
                column: "TipoPrestadorId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposPrestadores_Codigo",
                table: "TiposPrestadores",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposServicios_Codigo",
                table: "TiposServicios",
                column: "Codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutorizacionesDetalle");

            migrationBuilder.DropTable(
                name: "OutboxMensajes");

            migrationBuilder.DropTable(
                name: "Autorizaciones");

            migrationBuilder.DropTable(
                name: "TiposServicios");

            migrationBuilder.DropTable(
                name: "Afiliados");

            migrationBuilder.DropTable(
                name: "Prestadores");

            migrationBuilder.DropTable(
                name: "Contratantes");

            migrationBuilder.DropTable(
                name: "TiposPrestadores");

            migrationBuilder.DropTable(
                name: "Intermediarios");

            migrationBuilder.DropSequence(
                name: "SecuenciaAutorizacion");
        }
    }
}
