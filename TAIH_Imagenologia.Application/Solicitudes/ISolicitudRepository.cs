using TAIH_Imagenologia.Domain.Solicitudes;
using TAIH_Imagenologia.Domain.Entidades.Pacientes;
using TAIH_Imagenologia.Domain.Entidades.Personal;

namespace TAIH_Imagenologia.Application.Solicitudes;

public interface ISolicitudRepository
{
    Task<Solicitud?> ObtenerPorOrigenAsync(string moduloOrigen, string claveOrigen, CancellationToken cancellationToken);
    Task<Solicitud?> ObtenerPorFolioAsync(string folioSolicitud, CancellationToken cancellationToken);
    Task<PacienteReferencia?> ObtenerPacienteReferenciaAsync(Guid pacienteUuid, CancellationToken cancellationToken);
    Task<IReadOnlyList<PacienteReferencia>> ListarPacientesReferenciaAsync(CancellationToken cancellationToken);
    Task<PersonalReferencia?> ObtenerPersonalReferenciaAsync(Guid personalUuid, CancellationToken cancellationToken);
    Task<IReadOnlyList<PersonalReferencia>> ListarPersonalReferenciaAsync(CancellationToken cancellationToken);
    Task<EstudioCatalogo?> ObtenerEstudioActivoAsync(string codigo, CancellationToken cancellationToken);
    Task<string?> ObtenerCodigoEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken);
    Task<string?> ObtenerNombreEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken);
    Task<int?> ObtenerDuracionEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken);
    Task<bool> ExisteModalidadActivaAsync(string codigo, CancellationToken cancellationToken);
    Task<IReadOnlyList<EstudioProgramacionItem>> ListarEstudiosActivosAsync(
        string? modalidadCodigo,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<EquipoProgramacionItem>> ListarEquiposAsync(
        string modalidadCodigo,
        bool incluirNoOperativos,
        CancellationToken cancellationToken);
    Task<RealizacionConsultada?> ObtenerRealizacionAsync(long solicitudId, CancellationToken cancellationToken);
    Task<InformeConsultado?> ObtenerInformeAsync(long solicitudId, CancellationToken cancellationToken);
    Task<ProgramacionConsultada?> ObtenerProgramacionAsync(long solicitudId, CancellationToken cancellationToken);
    Task<long> ContarSolicitudesAsync(
        string? estado,
        string? moduloOrigen,
        string? prioridad,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<SolicitudListadoDatos>> ListarSolicitudesAsync(
        string? estado,
        string? moduloOrigen,
        string? prioridad,
        int offset,
        int limite,
        CancellationToken cancellationToken);
    Task<ResultadoRegistrarRealizacion> RegistrarRealizacionAsync(
        string folioSolicitud,
        string accessionNumber,
        string dicomStudyInstanceUid,
        string pacsStudyId,
        string? observaciones,
        CancellationToken cancellationToken);
    Task<ResultadoRegistrarInforme> RegistrarInformeAsync(
        string folioSolicitud,
        string radiologoUuid,
        string hallazgos,
        string impresion,
        CancellationToken cancellationToken);
    Task<ResultadoCancelarSolicitud> CancelarSolicitudAsync(
        string folioSolicitud,
        string motivoCancelacion,
        CancellationToken cancellationToken);
    Task<ResultadoCambiarEstadoSolicitud> CambiarEstadoSolicitudAsync(
        string folioSolicitud,
        string estadoDestino,
        string? motivoRechazo,
        CancellationToken cancellationToken);
    Task<bool> InsertarAsync(Solicitud solicitud, CancellationToken cancellationToken);
    Task<ResultadoReservarEquipo> ReservarEquipoAsync(
        long solicitudId,
        long equipoId,
        DateTime inicioUtc,
        DateTime finUtc,
        CancellationToken cancellationToken);
}

public enum EstadoRegistroRealizacion
{
    Registrada,
    SolicitudNoEncontrada,
    SolicitudNoProgramada,
    YaRealizada,
    ReferenciaDuplicada,
    AgendaNoEncontrada
}

public sealed record ResultadoRegistrarRealizacion(
    EstadoRegistroRealizacion Estado,
    long? EstudioRealizadoId = null,
    DateTime? RealizadoEn = null);

public enum EstadoRegistroInforme
{
    Registrado,
    SolicitudNoEncontrada,
    EstadoNoRealizado,
    RealizacionNoEncontrada,
    YaInformada
}

public sealed record ResultadoRegistrarInforme(
    EstadoRegistroInforme Estado,
    long? InformeId = null,
    long? EstudioRealizadoId = null,
    DateTime? FechaFirmaUtc = null);

public enum EstadoCancelacionSolicitud
{
    Cancelada,
    YaCancelada,
    SolicitudNoEncontrada,
    EstadoNoCancelable,
    AgendaNoEncontrada
}

public sealed record ResultadoCancelarSolicitud(
    EstadoCancelacionSolicitud Estado,
    Guid? SolicitudId = null,
    string? FolioSolicitud = null,
    string? MotivoCancelacion = null,
    DateTime? ActualizadaEnUtc = null);

public enum EstadoCambioSolicitud
{
    Cambiada,
    YaEstabaEnEseEstado,
    SolicitudNoEncontrada,
    TransicionNoPermitida
}

public sealed record ResultadoCambiarEstadoSolicitud(
    EstadoCambioSolicitud Estado,
    Guid? SolicitudId = null,
    string? FolioSolicitud = null,
    string? EstadoActual = null,
    string? MotivoRechazo = null,
    DateTime? ActualizadaEnUtc = null);

public sealed record SolicitudListadoDatos(
    Guid SolicitudId,
    string FolioSolicitud,
    string ModuloOrigen,
    string ClaveOrigen,
    string? FolioReferencia,
    string PacienteUuid,
    string MedicoSolicitanteUuid,
    string CodigoEstudio,
    string Prioridad,
    string Estado,
    string? Indicaciones,
    string? MotivoDevolucion,
    string? MotivoCancelacion,
    DateTime ActualizadaEn);
