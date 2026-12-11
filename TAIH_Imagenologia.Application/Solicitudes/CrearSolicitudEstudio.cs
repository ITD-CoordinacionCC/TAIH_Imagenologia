using MediatR;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record CrearSolicitudEstudioCommand(
    string? ModuloOrigen,
    string? ClaveOrigen,
    string? FolioReferencia,
    string? PacienteUuid,
    string? Estudio,
    string? Prioridad,
    string? MedicoSolicitanteUuid,
    string? Indicaciones) : IRequest<SolicitudCreada>;

public sealed record SolicitudCreada(
    Guid SolicitudId,
    string FolioSolicitud,
    string Estado,
    bool Nueva);

public sealed class CrearSolicitudEstudioHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<CrearSolicitudEstudioCommand, SolicitudCreada>
{
    private static readonly IReadOnlyDictionary<string, string> Modulos =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["URG"] = "urgencias",
            ["HOS"] = "piso_hospitalario",
            ["PISO"] = "piso_hospitalario",
            ["QX"] = "quirofano",
            ["CE"] = "consulta_externa"
        };

    public async Task<SolicitudCreada> Handle(
        CrearSolicitudEstudioCommand request,
        CancellationToken cancellationToken)
    {
        var modulo = Requerido(request.ModuloOrigen, "moduloOrigen").ToUpperInvariant();
        if (!Modulos.TryGetValue(modulo, out var moduloInterno))
            throw new SolicitudInvalidaException("moduloOrigen debe ser URG, HOS, QX o CE.");

        var clave = GuidValido(request.ClaveOrigen, "claveOrigen");
        var paciente = GuidValido(request.PacienteUuid, "pacienteUuid");
        var medico = GuidValido(request.MedicoSolicitanteUuid, "medicoSolicitanteUuid");
        var codigoEstudio = Requerido(request.Estudio, "estudio").ToUpperInvariant();
        var prioridad = Requerido(request.Prioridad, "prioridad").ToUpperInvariant();
        if (prioridad is not ("NORMAL" or "URGENTE" or "CRITICA"))
            throw new SolicitudInvalidaException("prioridad debe ser NORMAL, URGENTE o CRITICA.");

        var existente = await solicitudes.ObtenerPorOrigenAsync(moduloInterno, clave.ToString(), cancellationToken);
        if (existente is not null)
            return Mapear(existente, nueva: false);

        var estudio = await solicitudes.ObtenerEstudioActivoAsync(codigoEstudio, cancellationToken)
            ?? throw new SolicitudInvalidaException($"El estudio '{codigoEstudio}' no existe o está inactivo.");

        var solicitud = new Solicitud(
            moduloInterno,
            clave.ToString(),
            Limitar(Requerido(request.FolioReferencia, "folioReferencia"), 100, "folioReferencia"),
            paciente.ToString(),
            medico.ToString(),
            estudio.Id,
            estudio.ModalidadId,
            prioridad.ToLowerInvariant());
        solicitud.AgregarIndicaciones(Limitar(request.Indicaciones, 4000, "indicaciones"));

        if (await solicitudes.InsertarAsync(solicitud, cancellationToken))
            return Mapear(solicitud, nueva: true);

        // Otro intento concurrente pudo guardar la misma clave de origen.
        existente = await solicitudes.ObtenerPorOrigenAsync(moduloInterno, clave.ToString(), cancellationToken);
        if (existente is not null)
            return Mapear(existente, nueva: false);

        throw new InvalidOperationException("No se pudo guardar la solicitud. Intenta nuevamente.");
    }

    private static SolicitudCreada Mapear(Solicitud solicitud, bool nueva) =>
        new(solicitud.SolicitudUuid, solicitud.FolioSolicitud, EstadoApi(solicitud.Estado), nueva);

    internal static string EstadoApi(string estado) => estado.ToLowerInvariant() switch
    {
        "recibida" or "solicitada" => "SOLICITADA",
        "devuelta" or "rechazada" => "RECHAZADA",
        "programada" => "PROGRAMADA",
        "en_proceso" or "en_sala" => "EN_SALA",
        "realizada" => "REALIZADA",
        "resultado_disponible" or "informada" => "INFORMADA",
        "cancelada" => "CANCELADA",
        _ => estado.ToUpperInvariant()
    };

    private static string Requerido(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new SolicitudInvalidaException($"{field} es obligatorio.");
        return value.Trim();
    }

    private static string GuidValido(string? value, string field)
    {
        if (!Guid.TryParse(value, out var parsed))
            throw new SolicitudInvalidaException($"{field} debe ser un UUID válido.");
        return parsed.ToString();
    }

    private static string? Limitar(string? value, int maximo, string field)
    {
        if (value is null) return null;
        var limpio = value.Trim();
        if (limpio.Length > maximo)
            throw new SolicitudInvalidaException($"{field} no puede exceder {maximo} caracteres.");
        return limpio.Length == 0 ? null : limpio;
    }
}
