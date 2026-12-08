using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ArsPrimera.Autorizaciones.Api.Seguridad;
using ArsPrimera.Autorizaciones.Infrastructure;
using ArsPrimera.Autorizaciones.Infrastructure.Outbox;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArsPrimera.Autorizaciones.IntegrationTests;

/// <summary>
/// Levanta la API completa contra una base de datos SQL Server real y desechable.
/// Por defecto usa LocalDB; en CI se define AUTORIZACIONES_TEST_SQL con la cadena de conexión
/// al contenedor de SQL Server (sin el nombre de base de datos, que se genera aquí).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string ClaveJwt = "clave-de-pruebas-de-integracion-0123456789abcdef";

    private readonly string _cadenaConexion;

    public ApiFactory()
    {
        var servidor = Environment.GetEnvironmentVariable("AUTORIZACIONES_TEST_SQL")
            ?? "Server=(localdb)\\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

        _cadenaConexion = new SqlConnectionStringBuilder(servidor)
        {
            InitialCatalog = $"ArsAutorizaciones_Pruebas_{Guid.NewGuid():N}"
        }.ConnectionString;
    }

    public CapturadorEventos Eventos { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var configuracion = new Dictionary<string, string?>
        {
            [$"ConnectionStrings:{DependencyInjection.NombreCadenaConexion}"] = _cadenaConexion,
            ["BaseDatos:AplicarMigraciones"] = "false",
            ["Outbox:Habilitado"] = "false",
            ["Jwt:Clave"] = ClaveJwt,
            ["Jwt:HabilitarEmisionLocal"] = "true",
            ["Documentacion:Habilitada"] = "true",
            ["LimiteSolicitudes:PorMinuto"] = "100000",
            ["LimiteSolicitudes:TokenPorMinuto"] = "100000"
        };

        string[][] usuarios =
        [
            ["consulta", Roles.Consulta],
            ["operador", Roles.Operador],
            ["supervisor", Roles.Supervisor]
        ];

        for (var i = 0; i < usuarios.Length; i++)
        {
            configuracion[$"Jwt:Usuarios:{i}:Usuario"] = usuarios[i][0];
            configuracion[$"Jwt:Usuarios:{i}:Clave"] = $"{usuarios[i][0]}-clave";
            configuracion[$"Jwt:Usuarios:{i}:Roles:0"] = usuarios[i][1];
        }

        foreach (var (clave, valor) in configuracion)
        {
            builder.UseSetting(clave, valor);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPublicadorEventos>();
            services.AddSingleton<IPublicadorEventos>(Eventos);
        });
    }

    public async Task InitializeAsync() => await Services.AplicarMigracionesAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AutorizacionesDbContext>();
            SqlConnection.ClearAllPools();
            await contexto.Database.EnsureDeletedAsync();
        }

        await DisposeAsync();
    }

    public async Task<HttpClient> CrearClienteAsync(string? usuario)
    {
        var cliente = CreateClient();

        if (usuario is null)
        {
            return cliente;
        }

        var respuesta = await cliente.PostAsJsonAsync("/api/v1/auth/token", new SolicitudToken(usuario, $"{usuario}-clave"));
        respuesta.EnsureSuccessStatusCode();
        var token = await respuesta.Content.ReadFromJsonAsync<RespuestaToken>();

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return cliente;
    }
}

public sealed class CapturadorEventos : IPublicadorEventos
{
    public ConcurrentQueue<EventoIntegracion> Publicados { get; } = new();

    public bool Fallar { get; set; }

    public Task PublicarAsync(EventoIntegracion evento, CancellationToken cancellationToken)
    {
        if (Fallar)
        {
            throw new InvalidOperationException("Broker no disponible (simulado).");
        }

        Publicados.Enqueue(evento);
        return Task.CompletedTask;
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionApi : ICollectionFixture<ApiFactory>
{
    public const string Nombre = "api";
}
