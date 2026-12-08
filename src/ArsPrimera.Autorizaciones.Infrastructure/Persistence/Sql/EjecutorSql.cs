using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;

public sealed class OpcionesBaseDatos
{
    public const string Seccion = "BaseDatos";

    public int TimeoutComandoSegundos { get; set; } = 30;

    public int MaximoReintentos { get; set; } = 3;

    public bool AplicarMigraciones { get; set; }
}

/// <summary>
/// Punto único para ejecutar procedimientos almacenados: abre la conexión, aplica el timeout,
/// reintenta errores transitorios y traduce los errores de negocio de SQL Server.
/// </summary>
public sealed partial class EjecutorSql(
    string cadenaConexion,
    IOptions<OpcionesBaseDatos> opciones,
    ILogger<EjecutorSql> logger)
{
    private readonly OpcionesBaseDatos _opciones = opciones.Value;

    static EjecutorSql()
    {
        SqlMapper.AddTypeHandler(new DateOnlyHandler());
    }

    public Task<T> EjecutarAsync<T>(
        string procedimiento,
        object? parametros,
        Func<SqlConnection, CommandDefinition, Task<T>> operacion,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operacion);

        return ConReintentosAsync(
            procedimiento,
            async () =>
            {
                await using var conexion = new SqlConnection(cadenaConexion);
                await conexion.OpenAsync(cancellationToken);

                var comando = new CommandDefinition(
                    procedimiento,
                    parametros,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: _opciones.TimeoutComandoSegundos,
                    cancellationToken: cancellationToken);

                return await operacion(conexion, comando);
            },
            cancellationToken);
    }

    public Task<int> EjecutarAsync(string procedimiento, object? parametros, CancellationToken cancellationToken) =>
        EjecutarAsync(procedimiento, parametros, (c, cmd) => c.ExecuteAsync(cmd), cancellationToken);

    private async Task<T> ConReintentosAsync<T>(string procedimiento, Func<Task<T>> accion, CancellationToken cancellationToken)
    {
        for (var intento = 1; ; intento++)
        {
            try
            {
                return await accion();
            }
            catch (SqlException ex) when (ErroresSql.Traducir(ex) is { } traducida)
            {
                throw traducida;
            }
            catch (SqlException ex) when (ErroresSql.EsTransitorio(ex) && intento <= _opciones.MaximoReintentos)
            {
                var espera = TimeSpan.FromMilliseconds(200 * Math.Pow(2, intento - 1) + Random.Shared.Next(0, 100));
                LogReintento(logger, procedimiento, ex.Number, intento, espera.TotalMilliseconds);
                await Task.Delay(espera, cancellationToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Error transitorio {Numero} en {Procedimiento}; reintento {Intento} en {EsperaMs:0} ms")]
    private static partial void LogReintento(ILogger logger, string procedimiento, int numero, int intento, double esperaMs);

    private sealed class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value.ToDateTime(TimeOnly.MinValue);
        }

        public override DateOnly Parse(object value) => value switch
        {
            DateOnly fecha => fecha,
            DateTime fechaHora => DateOnly.FromDateTime(fechaHora),
            _ => throw new DataException($"No se puede convertir {value.GetType().Name} a DateOnly.")
        };
    }
}
