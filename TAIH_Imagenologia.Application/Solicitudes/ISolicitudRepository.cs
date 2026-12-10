using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Application.Solicitudes;

public interface ISolicitudRepository
{
    Task<Solicitud?> ObtenerPorOrigenAsync(string moduloOrigen, string claveOrigen, CancellationToken cancellationToken);
    Task<Solicitud?> ObtenerPorFolioAsync(string folioSolicitud, CancellationToken cancellationToken);
    Task<EstudioCatalogo?> ObtenerEstudioActivoAsync(string codigo, CancellationToken cancellationToken);
    Task<string?> ObtenerCodigoEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken);
    Task<int?> ObtenerDuracionEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken);
    Task<bool> InsertarAsync(Solicitud solicitud, CancellationToken cancellationToken);
    Task<ResultadoReservarEquipo> ReservarEquipoAsync(
        long solicitudId,
        long equipoId,
        DateTime inicioUtc,
        DateTime finUtc,
        CancellationToken cancellationToken);
}
