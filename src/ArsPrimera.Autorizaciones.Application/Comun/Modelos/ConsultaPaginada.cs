namespace ArsPrimera.Autorizaciones.Application.Comun.Modelos;

public abstract class ConsultaPaginada
{
    public const int TamanoPaginaMaximo = 100;

    public int Pagina { get; init; } = 1;

    public int TamanoPagina { get; init; } = 20;
}
