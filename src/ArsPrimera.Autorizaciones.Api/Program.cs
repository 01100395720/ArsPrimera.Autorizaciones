using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using ArsPrimera.Autorizaciones.Api;
using ArsPrimera.Autorizaciones.Api.Endpoints;
using ArsPrimera.Autorizaciones.Api.Middleware;
using ArsPrimera.Autorizaciones.Api.Seguridad;
using ArsPrimera.Autorizaciones.Application;
using ArsPrimera.Autorizaciones.Application.Comun.Abstracciones;
using ArsPrimera.Autorizaciones.Infrastructure;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 1_048_576;
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Errores consistentes (RFC 9457) con traceId para correlacionar con logs/trazas.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    ctx.ProblemDetails.Instance ??= $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
    ctx.ProblemDetails.Extensions["traceId"] = System.Diagnostics.Activity.Current?.TraceId.ToString() ?? ctx.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<ManejadorExcepciones>();

// Seguridad: JWT + autorización por roles.
builder.Services.AddOptions<OpcionesJwt>()
    .Bind(builder.Configuration.GetSection(OpcionesJwt.Seccion))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwt = builder.Configuration.GetSection(OpcionesJwt.Seccion).Get<OpcionesJwt>() ?? new OpcionesJwt();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Emisor,
            ValidAudience = jwt.Audiencia,
            IssuerSigningKey = jwt.ObtenerLlave(),
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Politicas.Lectura, p => p.RequireRole(Roles.Consulta, Roles.Operador, Roles.Supervisor))
    .AddPolicy(Politicas.Escritura, p => p.RequireRole(Roles.Operador, Roles.Supervisor))
    .AddPolicy(Politicas.Inactivacion, p => p.RequireRole(Roles.Supervisor))
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
builder.Services.AddSingleton<EmisorToken>();

// Protección ante abuso: límite por usuario autenticado (o IP) y uno más estricto para emitir tokens.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.User.Identity?.Name ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anonimo",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue("LimiteSolicitudes:PorMinuto", 600),
                Window = TimeSpan.FromMinutes(1)
            }));
    o.AddFixedWindowLimiter(PoliticasLimite.Autenticacion, l =>
    {
        l.PermitLimit = builder.Configuration.GetValue("LimiteSolicitudes:TokenPorMinuto", 20);
        l.Window = TimeSpan.FromMinutes(1);
    });
});

builder.Services.AddDocumentacionApi();
builder.Services.AddObservabilidad(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<CorrelacionMiddleware>();

if (app.Configuration.GetValue("Documentacion:Habilitada", app.Environment.IsDevelopment()))
{
    app.UseDocumentacionApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapAutenticacion();
app.MapAutorizaciones();
app.MapCatalogos();
app.MapSalud();

if (app.Configuration.GetValue<bool>($"{OpcionesBaseDatos.Seccion}:AplicarMigraciones"))
{
    await app.Services.AplicarMigracionesAsync();
}

await app.RunAsync();

/// <summary>Punto de entrada; público para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
