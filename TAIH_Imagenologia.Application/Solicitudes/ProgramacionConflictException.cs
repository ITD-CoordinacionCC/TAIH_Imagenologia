namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed class ProgramacionConflictException(string message) : Exception(message);

public sealed class SolicitudNoEncontradaException(string folio)
    : Exception($"No existe una solicitud con el folio '{folio}'.");

public sealed class EquipoNoEncontradoException(long equipoId)
    : Exception($"No existe el equipo con identificador {equipoId}.");
