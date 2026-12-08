using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Comun;
using ArsPrimera.Autorizaciones.Application.Comun.Abstracciones;
using FluentValidation;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Inactivar;

public sealed record InactivarAutorizacionCommand(long Id, string Motivo, string? Version) : IRequest;

public sealed class InactivarAutorizacionValidator : AbstractValidator<InactivarAutorizacionCommand>
{
    public InactivarAutorizacionValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0);

        RuleFor(x => x.Motivo)
            .NotEmpty()
            .WithMessage("Debe indicar el motivo de la inactivación.")
            .MaximumLength(250);

        RuleFor(x => x.Version)
            .Must(VersionRegistro.EsValida)
            .When(x => x.Version is not null)
            .WithMessage("El header If-Match no contiene una versión válida.");
    }
}

public sealed class InactivarAutorizacionHandler(
    IAutorizacionRepositorio repositorio,
    IUsuarioActual usuarioActual) : IRequestHandler<InactivarAutorizacionCommand>
{
    public Task Handle(InactivarAutorizacionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var version = request.Version is null ? null : VersionRegistro.Convertir(request.Version);

        return repositorio.InactivarAsync(
            new InactivacionAutorizacion(request.Id, request.Motivo.Trim(), usuarioActual.Nombre, version),
            cancellationToken);
    }
}
