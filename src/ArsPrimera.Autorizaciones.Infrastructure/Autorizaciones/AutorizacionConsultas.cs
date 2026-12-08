using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;
using ArsPrimera.Autorizaciones.Application.Comun;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Dapper;

namespace ArsPrimera.Autorizaciones.Infrastructure.Autorizaciones;

/// <summary>Lado de lectura (CQRS): proyecciones directas a DTO desde procedimientos almacenados.</summary>
internal sealed class AutorizacionConsultas(EjecutorSql ejecutor) : IAutorizacionConsultas
{
    public Task<ResultadoPaginado<AutorizacionResumenDto>> ListarAsync(
        ListarAutorizacionesQuery consulta,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(consulta);

        var parametros = new
        {
            NumeroAutorizacion = string.IsNullOrWhiteSpace(consulta.NumeroAutorizacion) ? null : consulta.NumeroAutorizacion.Trim(),
            consulta.AfiliadoId,
            consulta.PrestadorId,
            Estado = (byte?)consulta.Estado,
            consulta.FechaDesde,
            consulta.FechaHasta,
            consulta.Pagina,
            consulta.TamanoPagina
        };

        return ejecutor.EjecutarAsync(
            Procedimientos.ListarAutorizaciones,
            parametros,
            async (conexion, comando) =>
            {
                using var lector = await conexion.QueryMultipleAsync(comando);
                var total = await lector.ReadSingleAsync<long>();
                var elementos = (await lector.ReadAsync<AutorizacionResumenDto>()).ToList();
                return new ResultadoPaginado<AutorizacionResumenDto>(elementos, consulta.Pagina, consulta.TamanoPagina, (int)total);
            },
            cancellationToken);
    }

    public Task<AutorizacionDto?> ObtenerAsync(long id, CancellationToken cancellationToken) =>
        ejecutor.EjecutarAsync(
            Procedimientos.ObtenerAutorizacion,
            new { Id = id },
            async (conexion, comando) =>
            {
                using var lector = await conexion.QueryMultipleAsync(comando);
                var encabezado = await lector.ReadSingleOrDefaultAsync<EncabezadoFila>();

                if (encabezado is null)
                {
                    return null;
                }

                var servicios = (await lector.ReadAsync<ServicioAutorizadoDto>()).ToList();
                return encabezado.ADto(servicios);
            },
            cancellationToken);

    private sealed record EncabezadoFila
    {
        public long Id { get; init; }

        public string NumeroAutorizacion { get; init; } = string.Empty;

        public EstadoAutorizacion Estado { get; init; }

        public int AfiliadoId { get; init; }

        public string AfiliadoNombre { get; init; } = string.Empty;

        public int PrestadorId { get; init; }

        public string PrestadorNombre { get; init; } = string.Empty;

        public DateOnly FechaServicio { get; init; }

        public string? Observaciones { get; init; }

        public decimal MontoReclamadoTotal { get; init; }

        public decimal MontoArsTotal { get; init; }

        public decimal MontoAfiliadoTotal { get; init; }

        public DateTime FechaCreacion { get; init; }

        public string CreadoPor { get; init; } = string.Empty;

        public DateTime? FechaModificacion { get; init; }

        public string? ModificadoPor { get; init; }

        public DateTime? FechaInactivacion { get; init; }

        public string? InactivadoPor { get; init; }

        public string? MotivoInactivacion { get; init; }

        public byte[] RowVersion { get; init; } = [];

        public AutorizacionDto ADto(IReadOnlyList<ServicioAutorizadoDto> servicios) => new()
        {
            Id = Id,
            NumeroAutorizacion = NumeroAutorizacion,
            Estado = Estado,
            AfiliadoId = AfiliadoId,
            AfiliadoNombre = AfiliadoNombre,
            PrestadorId = PrestadorId,
            PrestadorNombre = PrestadorNombre,
            FechaServicio = FechaServicio,
            Observaciones = Observaciones,
            MontoReclamadoTotal = MontoReclamadoTotal,
            MontoArsTotal = MontoArsTotal,
            MontoAfiliadoTotal = MontoAfiliadoTotal,
            FechaCreacion = DateTime.SpecifyKind(FechaCreacion, DateTimeKind.Utc),
            CreadoPor = CreadoPor,
            FechaModificacion = ComoUtc(FechaModificacion),
            ModificadoPor = ModificadoPor,
            FechaInactivacion = ComoUtc(FechaInactivacion),
            InactivadoPor = InactivadoPor,
            MotivoInactivacion = MotivoInactivacion,
            Version = VersionRegistro.ATexto(RowVersion),
            Servicios = servicios
        };

        private static DateTime? ComoUtc(DateTime? fecha) =>
            fecha.HasValue ? DateTime.SpecifyKind(fecha.Value, DateTimeKind.Utc) : null;
    }
}
