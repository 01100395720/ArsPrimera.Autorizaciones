using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Application.Comun.Validaciones;
using FluentValidation;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;

public sealed class ListarAutorizacionesValidator : AbstractValidator<ListarAutorizacionesQuery>
{
    public ListarAutorizacionesValidator()
    {
        this.AgregarReglasPaginacion();

        RuleFor(x => x.NumeroAutorizacion)
            .MaximumLength(20);

        RuleFor(x => x.Estado)
            .IsInEnum();

        RuleFor(x => x.FechaHasta)
            .GreaterThanOrEqualTo(x => x.FechaDesde)
            .When(x => x.FechaDesde.HasValue && x.FechaHasta.HasValue)
            .WithMessage("La fecha hasta no puede ser menor que la fecha desde.");
    }
}

public sealed class ListarAutorizacionesHandler(IAutorizacionConsultas consultas)
    : IRequestHandler<ListarAutorizacionesQuery, ResultadoPaginado<AutorizacionResumenDto>>
{
    public Task<ResultadoPaginado<AutorizacionResumenDto>> Handle(
        ListarAutorizacionesQuery request,
        CancellationToken cancellationToken) =>
        consultas.ListarAsync(request, cancellationToken);
}
