using MediatR;

namespace TAIH_Imagenologia.Application.Health;

public sealed record ConsultarEstadoBaseDatosQuery : IRequest<bool>;

public sealed class ConsultarEstadoBaseDatosHandler(IDatabaseHealthRepository databaseHealth)
    : IRequestHandler<ConsultarEstadoBaseDatosQuery, bool>
{
    public Task<bool> Handle(
        ConsultarEstadoBaseDatosQuery request,
        CancellationToken cancellationToken) =>
        databaseHealth.CanConnectAsync(cancellationToken);
}
