using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using FluentValidation;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;

public abstract class DatosAutorizacionValidator<T> : AbstractValidator<T>
    where T : IDatosAutorizacion
{
    public const int DiasMaximosHaciaAtras = 365;
    public const int DiasMaximosHaciaAdelante = 90;

    protected DatosAutorizacionValidator(TimeProvider reloj)
    {
        ArgumentNullException.ThrowIfNull(reloj);

        RuleFor(x => x.PrestadorId)
            .GreaterThan(0);

        RuleFor(x => x.FechaServicio)
            .Must(fecha => EstaEnRangoPermitido(fecha, reloj))
            .WithMessage($"La fecha de servicio debe estar entre los últimos {DiasMaximosHaciaAtras} días y los próximos {DiasMaximosHaciaAdelante} días.");

        RuleFor(x => x.Observaciones)
            .MaximumLength(500);

        RuleFor(x => x.Servicios)
            .NotEmpty()
            .WithMessage("La autorización debe contener al menos un servicio.")
            .Must(s => s is null || s.Count <= ServiciosAutorizacion.MaximoServicios)
            .WithMessage($"La autorización no puede tener más de {ServiciosAutorizacion.MaximoServicios} servicios.");

        RuleForEach(x => x.Servicios)
            .SetValidator(new ServicioRequestValidator());
    }

    private static bool EstaEnRangoPermitido(DateOnly fecha, TimeProvider reloj)
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().Date);
        return fecha >= hoy.AddDays(-DiasMaximosHaciaAtras) && fecha <= hoy.AddDays(DiasMaximosHaciaAdelante);
    }
}

public sealed class ServicioRequestValidator : AbstractValidator<ServicioRequest>
{
    public ServicioRequestValidator()
    {
        RuleFor(x => x.TipoServicioId)
            .GreaterThan(0);

        RuleFor(x => x.MontoReclamado)
            .GreaterThan(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);

        RuleFor(x => x.Descripcion)
            .MaximumLength(250);
    }
}
