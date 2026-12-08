using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using FluentValidation;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Crear;

public sealed class CrearAutorizacionValidator : DatosAutorizacionValidator<CrearAutorizacionCommand>
{
    public const int LongitudMaximaIdempotencyKey = 100;

    public CrearAutorizacionValidator(TimeProvider reloj)
        : base(reloj)
    {
        RuleFor(x => x.AfiliadoId)
            .GreaterThan(0);

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .WithMessage("El header Idempotency-Key es requerido.")
            .MaximumLength(LongitudMaximaIdempotencyKey);
    }
}
