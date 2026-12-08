using ArsPrimera.Autorizaciones.Infrastructure.Outbox;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ArsPrimera.Autorizaciones.Api;

internal static class Configuracion
{
    public static IServiceCollection AddDocumentacionApi(this IServiceCollection services)
    {
        services.AddOpenApi(o => o.AddDocumentTransformer((documento, _, _) =>
        {
            documento.Info = new OpenApiInfo
            {
                Title = "ARS Primera - Autorizaciones",
                Version = "v1",
                Description = "API para registrar, consultar, modificar e inactivar autorizaciones de servicios de salud. " +
                              "Obtenga un token en POST /api/v1/auth/token y envíelo como Bearer."
            };

            documento.Components ??= new OpenApiComponents();
            documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            documento.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Token JWT emitido por /api/v1/auth/token"
            };

            documento.Security ??= [];
            documento.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", documento)] = []
            });

            return Task.CompletedTask;
        }));

        return services;
    }

    public static WebApplication UseDocumentacionApi(this WebApplication app)
    {
        app.MapOpenApi().AllowAnonymous();
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint("/openapi/v1.json", "Autorizaciones v1");
            o.RoutePrefix = "swagger";
            o.DocumentTitle = "ARS Primera - Autorizaciones";
        });
        return app;
    }

    /// <summary>
    /// Trazas y métricas con OpenTelemetry. Se exportan por OTLP solo si se configura
    /// OTEL_EXPORTER_OTLP_ENDPOINT (p. ej. hacia Jaeger, Grafana o Azure Monitor).
    /// </summary>
    public static IServiceCollection AddObservabilidad(this IServiceCollection services, IConfiguration configuration)
    {
        var exportar = !string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService("ars-autorizaciones-api"))
            .WithTracing(t =>
            {
                t.AddAspNetCoreInstrumentation(o => o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation()
                    .AddSource(ProcesadorOutbox.NombreFuente);

                if (exportar)
                {
                    t.AddOtlpExporter();
                }
            })
            .WithMetrics(m =>
            {
                m.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();

                if (exportar)
                {
                    m.AddOtlpExporter();
                }
            });

        return services;
    }
}
