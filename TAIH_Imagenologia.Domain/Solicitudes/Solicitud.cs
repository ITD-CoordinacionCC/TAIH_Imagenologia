namespace TAIH_Imagenologia.Domain.Solicitudes;

public sealed class Solicitud
{
    public long Id { get; private set; }
    public Guid SolicitudUuid { get; private set; }
    // null funciona como sentinel de EF para omitir el campo y recuperar el DEFAULT de PostgreSQL.
    public string FolioSolicitud { get; private set; } = null!;
    public string ModuloOrigen { get; private set; } = string.Empty;
    public string SolicitudExternaId { get; private set; } = string.Empty;
    public string? FolioReferencia { get; private set; }
    public string PacienteIdExterno { get; private set; } = string.Empty;
    public string MedicoSolicitanteId { get; private set; } = string.Empty;
    public long EstudioCatalogoId { get; private set; }
    public long ModalidadId { get; private set; }
    public string Prioridad { get; private set; } = string.Empty;
    public string Estado { get; private set; } = string.Empty;
    public string? Indicaciones { get; private set; }
    public string? MotivoDevolucion { get; private set; }
    public string? MotivoCancelacion { get; private set; }
    public DateTime CreadaEn { get; private set; }
    public DateTime ActualizadaEn { get; private set; }

    private Solicitud() { }

    public Solicitud(
        string moduloOrigen,
        string solicitudExternaId,
        string? folioReferencia,
        string pacienteIdExterno,
        string medicoSolicitanteId,
        long estudioCatalogoId,
        long modalidadId,
        string prioridad)
    {
        ModuloOrigen = moduloOrigen;
        SolicitudExternaId = solicitudExternaId;
        FolioReferencia = folioReferencia;
        PacienteIdExterno = pacienteIdExterno;
        MedicoSolicitanteId = medicoSolicitanteId;
        EstudioCatalogoId = estudioCatalogoId;
        ModalidadId = modalidadId;
        Prioridad = prioridad;
        Estado = "SOLICITADA";
        Indicaciones = null;
    }

    public void AgregarIndicaciones(string? indicaciones) => Indicaciones = indicaciones;

    public void Programar()
    {
        if (!string.Equals(Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo se pueden programar solicitudes en estado SOLICITADA.");

        Estado = "PROGRAMADA";
        ActualizadaEn = DateTime.UtcNow;
    }

    public void MarcarRealizada()
    {
        if (!string.Equals(Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo se pueden marcar como realizadas las solicitudes PROGRAMADA.");

        Estado = "REALIZADA";
        ActualizadaEn = DateTime.UtcNow;
    }

    public void MarcarInformada(DateTime fechaFirmaUtc)
    {
        if (!string.Equals(Estado, "REALIZADA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo se pueden informar solicitudes REALIZADA.");

        Estado = "INFORMADA";
        ActualizadaEn = fechaFirmaUtc;
    }

    public void Rechazar(string motivo)
    {
        if (!string.Equals(Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo se pueden rechazar solicitudes SOLICITADA.");

        Estado = "RECHAZADA";
        MotivoDevolucion = motivo;
        ActualizadaEn = DateTime.UtcNow;
    }

    public void Cancelar(string motivo)
    {
        if (!string.Equals(Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo se pueden cancelar solicitudes SOLICITADA o PROGRAMADA.");

        Estado = "CANCELADA";
        MotivoCancelacion = motivo;
        ActualizadaEn = DateTime.UtcNow;
    }
}
