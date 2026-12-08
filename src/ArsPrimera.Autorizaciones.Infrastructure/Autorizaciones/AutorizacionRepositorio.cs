using System.Data;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Dapper;

namespace ArsPrimera.Autorizaciones.Infrastructure.Autorizaciones;

/// <summary>
/// Escrituras de autorizaciones mediante procedimientos almacenados. Cada procedimiento es una
/// transacción completa (encabezado + servicios + evento en el outbox).
/// </summary>
internal sealed class AutorizacionRepositorio(EjecutorSql ejecutor) : IAutorizacionRepositorio
{
    public Task<ResultadoCreacion> CrearAsync(
        Autorizacion autorizacion,
        string idempotencyKey,
        string hashSolicitud,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(autorizacion);

        var parametros = new
        {
            autorizacion.AfiliadoId,
            autorizacion.PrestadorId,
            autorizacion.FechaServicio,
            autorizacion.Observaciones,
            autorizacion.MontoReclamadoTotal,
            autorizacion.MontoArsTotal,
            autorizacion.MontoAfiliadoTotal,
            Usuario = autorizacion.CreadoPor,
            IdempotencyKey = idempotencyKey,
            HashSolicitud = hashSolicitud,
            Servicios = ATablaServicios(autorizacion.Detalles)
        };

        return ejecutor.EjecutarAsync(
            Procedimientos.CrearAutorizacion,
            parametros,
            (conexion, comando) => conexion.QuerySingleAsync<ResultadoCreacion>(comando),
            cancellationToken);
    }

    public Task ActualizarAsync(ActualizacionAutorizacion actualizacion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(actualizacion);

        var parametros = new
        {
            actualizacion.Id,
            actualizacion.Version,
            actualizacion.PrestadorId,
            actualizacion.FechaServicio,
            actualizacion.Observaciones,
            actualizacion.Servicios.MontoReclamadoTotal,
            actualizacion.Servicios.MontoArsTotal,
            actualizacion.Servicios.MontoAfiliadoTotal,
            actualizacion.Usuario,
            Servicios = ATablaServicios(actualizacion.Servicios.Detalles)
        };

        return ejecutor.EjecutarAsync(Procedimientos.ActualizarAutorizacion, parametros, cancellationToken);
    }

    public Task InactivarAsync(InactivacionAutorizacion inactivacion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inactivacion);

        var parametros = new
        {
            inactivacion.Id,
            inactivacion.Motivo,
            inactivacion.Usuario,
            inactivacion.Version
        };

        return ejecutor.EjecutarAsync(Procedimientos.InactivarAutorizacion, parametros, cancellationToken);
    }

    internal static SqlMapper.ICustomQueryParameter ATablaServicios(IEnumerable<AutorizacionDetalle> detalles)
    {
        var tabla = new DataTable();
        tabla.Locale = System.Globalization.CultureInfo.InvariantCulture;
        tabla.Columns.Add("Orden", typeof(int));
        tabla.Columns.Add("TipoServicioId", typeof(int));
        tabla.Columns.Add("Descripcion", typeof(string));
        tabla.Columns.Add("MontoReclamado", typeof(decimal));
        tabla.Columns.Add("PorcentajeCobertura", typeof(decimal));
        tabla.Columns.Add("MontoArs", typeof(decimal));
        tabla.Columns.Add("MontoAfiliado", typeof(decimal));

        var orden = 0;
        foreach (var d in detalles)
        {
            tabla.Rows.Add(
                ++orden,
                d.TipoServicioId,
                (object?)d.Descripcion ?? DBNull.Value,
                d.MontoReclamado,
                d.PorcentajeCobertura,
                d.MontoArs,
                d.MontoAfiliado);
        }

        return tabla.AsTableValuedParameter(Procedimientos.TipoServicios);
    }
}
