using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Infrastructure.Autorizaciones;
using ArsPrimera.Autorizaciones.Infrastructure.Catalogos;
using ArsPrimera.Autorizaciones.Infrastructure.Cobertura;
using ArsPrimera.Autorizaciones.Infrastructure.Outbox;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArsPrimera.Autorizaciones.Infrastructure;

public static class DependencyInjection
{
    public const string NombreCadenaConexion = "Autorizaciones";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var cadenaConexion = configuration.GetConnectionString(NombreCadenaConexion)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{NombreCadenaConexion}'.");

        services.AddOptions<OpcionesBaseDatos>().Bind(configuration.GetSection(OpcionesBaseDatos.Seccion));
        services.AddOptions<OpcionesOutbox>().Bind(configuration.GetSection(OpcionesOutbox.Seccion));
        services.AddOptions<OpcionesRabbitMq>().Bind(configuration.GetSection(OpcionesRabbitMq.Seccion));
        services.AddOptions<OpcionesCobertura>()
            .Bind(configuration.GetSection(OpcionesCobertura.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<OpcionesCobertura>, ValidadorOpcionesCobertura>();

        // EF Core se usa solo para versionar el esquema (migraciones) y para el health check;
        // las operaciones de negocio pasan por procedimientos almacenados con Dapper.
        services.AddDbContext<AutorizacionesDbContext>(options =>
            options.UseSqlServer(cadenaConexion, sql => sql.EnableRetryOnFailure()));

        services.AddSingleton(sp => new EjecutorSql(
            cadenaConexion,
            sp.GetRequiredService<IOptions<OpcionesBaseDatos>>(),
            sp.GetRequiredService<ILogger<EjecutorSql>>()));

        services.AddScoped<IAutorizacionRepositorio, AutorizacionRepositorio>();
        services.AddScoped<IAutorizacionConsultas, AutorizacionConsultas>();
        services.AddScoped<ICatalogoConsultas, CatalogoConsultas>();
        services.AddSingleton<IPoliticaCobertura, PoliticaCoberturaConfigurable>();

        if (string.IsNullOrWhiteSpace(configuration[$"{OpcionesRabbitMq.Seccion}:Uri"]))
        {
            services.AddSingleton<IPublicadorEventos, PublicadorEventosLog>();
        }
        else
        {
            services.AddSingleton<IPublicadorEventos, PublicadorRabbitMq>();
        }

        services.AddSingleton<ProcesadorOutbox>();
        services.AddHostedService(sp => sp.GetRequiredService<ProcesadorOutbox>());

        services.AddHealthChecks()
            .AddDbContextCheck<AutorizacionesDbContext>("sqlserver", tags: ["ready"]);

        return services;
    }

    /// <summary>Aplica las migraciones pendientes (esquema, datos iniciales y procedimientos almacenados).</summary>
    public static async Task AplicarMigracionesAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var contexto = scope.ServiceProvider.GetRequiredService<AutorizacionesDbContext>();
        await contexto.Database.MigrateAsync(cancellationToken);
    }
}
