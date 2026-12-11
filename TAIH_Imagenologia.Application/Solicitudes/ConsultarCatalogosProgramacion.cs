using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record EstudioProgramacionItem(
    long EstudioCatalogoId,
    string Codigo,
    string Nombre,
    string Modalidad,
    string NombreModalidad,
    int DuracionMinutos,
    bool RequiereContraste,
    string? Indicaciones);

public sealed record EquipoProgramacionItem(
    long EquipoId,
    string Codigo,
    string Nombre,
    string Modalidad,
    string NombreModalidad,
    string? Sala,
    string Estado);

public sealed record ListarEstudiosActivosQuery(string? Modalidad)
    : IRequest<IReadOnlyList<EstudioProgramacionItem>>;

public sealed class ListarEstudiosActivosHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ListarEstudiosActivosQuery, IReadOnlyList<EstudioProgramacionItem>>
{
    public async Task<IReadOnlyList<EstudioProgramacionItem>> Handle(
        ListarEstudiosActivosQuery request,
        CancellationToken cancellationToken)
    {
        var modalidad = NormalizarModalidad(request.Modalidad);
        if (modalidad is not null &&
            !await solicitudes.ExisteModalidadActivaAsync(modalidad, cancellationToken))
            throw new SolicitudInvalidaException($"La modalidad '{modalidad}' no existe o está inactiva.");

        return await solicitudes.ListarEstudiosActivosAsync(modalidad, cancellationToken);
    }

    internal static string? NormalizarModalidad(string? modalidad) =>
        string.IsNullOrWhiteSpace(modalidad) ? null : modalidad.Trim().ToUpperInvariant();
}

public sealed record ListarEquiposPorModalidadQuery(string? Modalidad, bool IncluirNoOperativos = false)
    : IRequest<IReadOnlyList<EquipoProgramacionItem>>;

public sealed class ListarEquiposPorModalidadHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ListarEquiposPorModalidadQuery, IReadOnlyList<EquipoProgramacionItem>>
{
    public async Task<IReadOnlyList<EquipoProgramacionItem>> Handle(
        ListarEquiposPorModalidadQuery request,
        CancellationToken cancellationToken)
    {
        var modalidad = ListarEstudiosActivosHandler.NormalizarModalidad(request.Modalidad);
        if (modalidad is null)
            throw new SolicitudInvalidaException("El parámetro modalidad es obligatorio (por ejemplo RX, US, CT o MR).");
        if (!await solicitudes.ExisteModalidadActivaAsync(modalidad, cancellationToken))
            throw new SolicitudInvalidaException($"La modalidad '{modalidad}' no existe o está inactiva.");

        return await solicitudes.ListarEquiposAsync(modalidad, request.IncluirNoOperativos, cancellationToken);
    }
}
