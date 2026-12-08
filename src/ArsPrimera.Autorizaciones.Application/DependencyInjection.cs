using System.Reflection;
using ArsPrimera.Autorizaciones.Application.Comun.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ArsPrimera.Autorizaciones.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(assembly);
            config.AddOpenBehavior(typeof(LoggingBehavior<,>));
            config.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddMemoryCache(options => options.SizeLimit = 1_000);

        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
