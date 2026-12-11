using MediatR;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Application.Personal;

public sealed record ListarPersonalReferenciaQuery : IRequest<IReadOnlyList<PersonalReferenciaItem>>;

public sealed record PersonalReferenciaItem(Guid PersonalUuid, string NombreCompleto);

public sealed class ListarPersonalReferenciaHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ListarPersonalReferenciaQuery, IReadOnlyList<PersonalReferenciaItem>>
{
    public async Task<IReadOnlyList<PersonalReferenciaItem>> Handle(
        ListarPersonalReferenciaQuery request,
        CancellationToken cancellationToken)
    {
        var personal = await solicitudes.ListarPersonalReferenciaAsync(cancellationToken);
        return personal.Select(persona => new PersonalReferenciaItem(
            persona.PersonalUuid,
            persona.NombreCompleto)).ToArray();
    }
}
