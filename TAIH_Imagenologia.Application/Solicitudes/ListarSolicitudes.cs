using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record ListarSolicitudesQuery(
    string? Estado,
    string? ModuloOrigen,
    string? Prioridad,
    int Pagina = 1,
    int Tamano = 25) : IRequest<SolicitudesPaginadas>;

public sealed record SolicitudListaItem(
    Guid SolicitudId,
    string FolioSolicitud,
    string ModuloOrigen,
    string ClaveOrigen,
    string? FolioReferencia,
    string PacienteUuid,
    string MedicoSolicitanteUuid,
    string Estudio,
    string Prioridad,
    string Estado,
    string? Indicaciones,
    string? MotivoDevolucion,
    string? MotivoCancelacion,
    string FechaActualizacion);

public sealed record SolicitudesPaginadas(
    int Pagina,
    int Tamano,
    long Total,
    int TotalPaginas,
    IReadOnlyList<SolicitudListaItem> Solicitudes);

public sealed class ListarSolicitudesHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ListarSolicitudesQuery, SolicitudesPaginadas>
{
    private static readonly HashSet<string> Estados = new(StringComparer.OrdinalIgnoreCase)
    {
        "SOLICITADA", "PROGRAMADA", "REALIZADA", "INFORMADA", "CANCELADA", "RECHAZADA"
    };

    private static readonly IReadOnlyDictionary<string, string> Modulos =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["URG"] = "urgencias",
            ["HOS"] = "piso_hospitalario",
            ["PISO"] = "piso_hospitalario",
            ["QX"] = "quirofano",
            ["CE"] = "consulta_externa"
        };

    public async Task<SolicitudesPaginadas> Handle(
        ListarSolicitudesQuery request,
        CancellationToken cancellationToken)
    {
        if (request.Pagina < 1)
            throw new SolicitudInvalidaException("pagina debe ser mayor que cero.");
        if (request.Pagina > 1_000_000)
            throw new SolicitudInvalidaException("pagina no puede ser mayor que 1000000.");
        if (request.Tamano is < 1 or > 100)
            throw new SolicitudInvalidaException("tamano debe estar entre 1 y 100.");

        var estado = string.IsNullOrWhiteSpace(request.Estado) ? null : request.Estado.Trim().ToUpperInvariant();
        if (estado is not null && !Estados.Contains(estado))
            throw new SolicitudInvalidaException("estado debe ser SOLICITADA, PROGRAMADA, REALIZADA, INFORMADA, CANCELADA o RECHAZADA.");

        string? moduloInterno = null;
        if (!string.IsNullOrWhiteSpace(request.ModuloOrigen))
        {
            var codigo = request.ModuloOrigen.Trim().ToUpperInvariant();
            if (!Modulos.TryGetValue(codigo, out moduloInterno))
                throw new SolicitudInvalidaException("moduloOrigen debe ser URG, HOS, QX o CE.");
        }

        var offset = checked((request.Pagina - 1) * request.Tamano);
        var prioridad = string.IsNullOrWhiteSpace(request.Prioridad)
            ? null
            : request.Prioridad.Trim().ToUpperInvariant();
        if (prioridad is not null && prioridad is not ("NORMAL" or "URGENTE" or "CRITICA"))
            throw new SolicitudInvalidaException("prioridad debe ser NORMAL, URGENTE o CRITICA.");

        var total = await solicitudes.ContarSolicitudesAsync(estado, moduloInterno, prioridad, cancellationToken);
        var rows = await solicitudes.ListarSolicitudesAsync(
            estado, moduloInterno, prioridad, offset, request.Tamano, cancellationToken);
        var items = rows.Select(row => new SolicitudListaItem(
            row.SolicitudId,
            row.FolioSolicitud,
            ConsultarSolicitudEstudioHandler.ModuloApi(row.ModuloOrigen),
            row.ClaveOrigen,
            row.FolioReferencia,
            row.PacienteUuid,
            row.MedicoSolicitanteUuid,
            row.CodigoEstudio,
            row.Prioridad.ToUpperInvariant(),
            CrearSolicitudEstudioHandler.EstadoApi(row.Estado),
            row.Indicaciones,
            row.MotivoDevolucion,
            row.MotivoCancelacion,
            FechaImagenologia.FormatearLocal(row.ActualizadaEn)))
            .ToArray();

        var totalPaginas = total == 0 ? 0 : (int)Math.Ceiling(total / (double)request.Tamano);
        return new SolicitudesPaginadas(request.Pagina, request.Tamano, total, totalPaginas, items);
    }
}
