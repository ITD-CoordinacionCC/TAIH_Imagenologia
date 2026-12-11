using MediatR;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Application.Pacientes;

public sealed record ListarPacientesReferenciaQuery : IRequest<IReadOnlyList<PacienteReferenciaItem>>;

public sealed record PacienteReferenciaItem(Guid PacienteUuid, string NumeroExpediente, string NombreCompleto);

public sealed class ListarPacientesReferenciaHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ListarPacientesReferenciaQuery, IReadOnlyList<PacienteReferenciaItem>>
{
    public async Task<IReadOnlyList<PacienteReferenciaItem>> Handle(
        ListarPacientesReferenciaQuery request,
        CancellationToken cancellationToken)
    {
        var pacientes = await solicitudes.ListarPacientesReferenciaAsync(cancellationToken);
        return pacientes.Select(paciente => new PacienteReferenciaItem(
            paciente.PacienteUuid,
            paciente.NumeroExpediente,
            paciente.NombreCompleto)).ToArray();
    }
}
