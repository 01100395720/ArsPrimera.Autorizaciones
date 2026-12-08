using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using FluentValidation;

namespace ArsPrimera.Autorizaciones.Application.Comun.Validaciones;

public static class ReglasPaginacion
{
    public static void AgregarReglasPaginacion<T>(this AbstractValidator<T> validator)
        where T : ConsultaPaginada
    {
        ArgumentNullException.ThrowIfNull(validator);

        validator.RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1);

        validator.RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, ConsultaPaginada.TamanoPaginaMaximo);
    }
}
