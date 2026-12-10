using MediatR;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Application.Equipos;

public sealed record CrearMantenimientoEquipoCommand(
    long EquipoId,
    string? Tipo,
    DateTimeOffset InicioProgramado,
    DateTimeOffset FinProgramado,
    string? Observaciones,
    string? ResponsableId) : IRequest<MantenimientoProgramado>;

public sealed record ListarMantenimientosEquipoQuery(long EquipoId)
    : IRequest<IReadOnlyList<MantenimientoProgramado>>;

public sealed record CambiarEstadoMantenimientoCommand(
    long EquipoId,
    long MantenimientoId,
    string? Estado) : IRequest<MantenimientoProgramado>;

public sealed class MantenimientoNoEncontradoException(long mantenimientoId)
    : Exception($"No existe el mantenimiento con identificador {mantenimientoId} para ese equipo.");

public sealed class MantenimientoConflictException(string message) : Exception(message);

public sealed class CrearMantenimientoEquipoHandler(IMantenimientoEquipoRepository mantenimientos)
    : IRequestHandler<CrearMantenimientoEquipoCommand, MantenimientoProgramado>
{
    public async Task<MantenimientoProgramado> Handle(
        CrearMantenimientoEquipoCommand request,
        CancellationToken cancellationToken)
    {
        if (request.EquipoId <= 0)
            throw new SolicitudInvalidaException("equipoId debe ser mayor que cero.");
        var tipo = request.Tipo?.Trim().ToLowerInvariant();
        if (tipo is not ("preventivo" or "correctivo" or "revision"))
            throw new SolicitudInvalidaException("tipo debe ser preventivo, correctivo o revision.");
        if (request.InicioProgramado == default || request.FinProgramado == default)
            throw new SolicitudInvalidaException("inicioProgramado y finProgramado son obligatorios.");

        var inicioUtc = request.InicioProgramado.UtcDateTime;
        var finUtc = request.FinProgramado.UtcDateTime;
        if (inicioUtc <= DateTime.UtcNow)
            throw new SolicitudInvalidaException("inicioProgramado debe ser una fecha futura.");
        if (finUtc <= inicioUtc)
            throw new SolicitudInvalidaException("finProgramado debe ser posterior a inicioProgramado.");

        var observaciones = Opcional(request.Observaciones, 4000, "observaciones");
        var responsableId = Opcional(request.ResponsableId, 100, "responsableId");
        var result = await mantenimientos.CrearAsync(
            request.EquipoId, tipo, inicioUtc, finUtc, observaciones, responsableId, cancellationToken);

        return result.Estado switch
        {
            EstadoCrearMantenimiento.Creado => result.Mantenimiento!,
            EstadoCrearMantenimiento.EquipoNoEncontrado => throw new EquipoNoEncontradoException(request.EquipoId),
            EstadoCrearMantenimiento.EquipoNoOperativo => throw new MantenimientoConflictException(
                "Solo se puede programar mantenimiento para equipos con estado operativo."),
            EstadoCrearMantenimiento.PeriodoOcupado => throw new MantenimientoConflictException(
                "El periodo se cruza con otra reserva o mantenimiento activo del equipo."),
            _ => throw new InvalidOperationException("No se pudo crear el mantenimiento.")
        };
    }

    private static string? Opcional(string? value, int maxLength, string field)
    {
        if (value is null) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new SolicitudInvalidaException($"{field} no puede exceder {maxLength} caracteres.");
        return normalized.Length == 0 ? null : normalized;
    }
}

public sealed class ListarMantenimientosEquipoHandler(IMantenimientoEquipoRepository mantenimientos)
    : IRequestHandler<ListarMantenimientosEquipoQuery, IReadOnlyList<MantenimientoProgramado>>
{
    public async Task<IReadOnlyList<MantenimientoProgramado>> Handle(
        ListarMantenimientosEquipoQuery request,
        CancellationToken cancellationToken)
    {
        if (request.EquipoId <= 0)
            throw new SolicitudInvalidaException("equipoId debe ser mayor que cero.");

        var result = await mantenimientos.ListarAsync(request.EquipoId, cancellationToken);
        if (result.Estado == EstadoConsultarMantenimientos.EquipoNoEncontrado)
            throw new EquipoNoEncontradoException(request.EquipoId);
        return result.Mantenimientos;
    }
}

public sealed class CambiarEstadoMantenimientoHandler(IMantenimientoEquipoRepository mantenimientos)
    : IRequestHandler<CambiarEstadoMantenimientoCommand, MantenimientoProgramado>
{
    public async Task<MantenimientoProgramado> Handle(
        CambiarEstadoMantenimientoCommand request,
        CancellationToken cancellationToken)
    {
        if (request.EquipoId <= 0 || request.MantenimientoId <= 0)
            throw new SolicitudInvalidaException("equipoId y mantenimientoId deben ser mayores que cero.");
        var estado = request.Estado?.Trim().ToLowerInvariant();
        if (estado is not ("completado" or "cancelado"))
            throw new SolicitudInvalidaException("estado debe ser completado o cancelado.");

        var result = await mantenimientos.CambiarEstadoAsync(
            request.EquipoId, request.MantenimientoId, estado, cancellationToken);
        return result.Estado switch
        {
            EstadoActualizarMantenimiento.Actualizado => result.Mantenimiento!,
            EstadoActualizarMantenimiento.EquipoNoEncontrado => throw new EquipoNoEncontradoException(request.EquipoId),
            EstadoActualizarMantenimiento.MantenimientoNoEncontrado =>
                throw new MantenimientoNoEncontradoException(request.MantenimientoId),
            EstadoActualizarMantenimiento.EstadoNoPermitido => throw new MantenimientoConflictException(
                "Solo se pueden completar o cancelar mantenimientos programados o en proceso."),
            _ => throw new InvalidOperationException("No se pudo actualizar el mantenimiento.")
        };
    }
}
