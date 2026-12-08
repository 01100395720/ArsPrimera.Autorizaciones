using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Comun;
using FluentValidation;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Actualizar;

public sealed class ActualizarAutorizacionValidator : DatosAutorizacionValidator<ActualizarAutorizacionCommand>
{
    public ActualizarAutorizacionValidator(TimeProvider reloj)
        : base(reloj)
    {
        RuleFor(x => x.Id)
            .GreaterThan(0);

        RuleFor(x => x.Version)
            .Must(VersionRegistro.EsValida)
            .WithMessage("El header If-Match no contiene una versión válida.");
    }
}
