using MediatR;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Application.Equipos;

public sealed record ListarModalidadesEquipoQuery : IRequest<IReadOnlyList<ModalidadEquipoItem>>;
public sealed record CrearEquipoCommand(string? Codigo, string? Nombre, string? Modalidad, string? Sala, string? Estado) : IRequest<EquipoGestionItem>;
public sealed record ActualizarEquipoCommand(long EquipoId, string? Codigo, string? Nombre, string? Modalidad, string? Sala, string? Estado) : IRequest<EquipoGestionItem>;

public sealed class EquipoGestionNoEncontradoException(long id) : Exception($"No existe el equipo con identificador {id}.");
public sealed class EquipoConflictException(string message) : Exception(message);

public sealed class ListarModalidadesEquipoHandler(IEquipoRepository equipos)
    : IRequestHandler<ListarModalidadesEquipoQuery, IReadOnlyList<ModalidadEquipoItem>>
{
    public Task<IReadOnlyList<ModalidadEquipoItem>> Handle(ListarModalidadesEquipoQuery request, CancellationToken cancellationToken) =>
        equipos.ListarModalidadesAsync(cancellationToken);
}

public sealed class CrearEquipoHandler(IEquipoRepository equipos)
    : IRequestHandler<CrearEquipoCommand, EquipoGestionItem>
{
    public async Task<EquipoGestionItem> Handle(CrearEquipoCommand request, CancellationToken cancellationToken)
    {
        var datos = Validar(request.Codigo, request.Nombre, request.Modalidad, request.Sala, request.Estado);
        return Mapear(await equipos.CrearAsync(datos, cancellationToken));
    }

    internal static EquipoEdicion Validar(string? codigo, string? nombre, string? modalidad, string? sala, string? estado)
    {
        var c = codigo?.Trim().ToUpperInvariant();
        var n = nombre?.Trim();
        var m = modalidad?.Trim().ToUpperInvariant();
        var s = string.IsNullOrWhiteSpace(sala) ? null : sala.Trim();
        var e = string.IsNullOrWhiteSpace(estado) ? "operativo" : estado.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(c) || c.Length > 40) throw new SolicitudInvalidaException("codigo es obligatorio y debe tener máximo 40 caracteres.");
        if (string.IsNullOrWhiteSpace(n) || n.Length > 120) throw new SolicitudInvalidaException("nombre es obligatorio y debe tener máximo 120 caracteres.");
        if (string.IsNullOrWhiteSpace(m) || m.Length > 12) throw new SolicitudInvalidaException("modalidad es obligatoria.");
        if (s?.Length > 80) throw new SolicitudInvalidaException("sala no puede exceder 80 caracteres.");
        if (e is not ("operativo" or "mantenimiento" or "fuera_servicio" or "inactivo"))
            throw new SolicitudInvalidaException("estado debe ser operativo, mantenimiento, fuera_servicio o inactivo.");
        return new EquipoEdicion(c, n, m, s, e);
    }

    internal static EquipoGestionItem Mapear(ResultadoEquipo result) => result.Estado switch
    {
        EstadoResultadoEquipo.Guardado => result.Equipo!,
        EstadoResultadoEquipo.ModalidadNoEncontrada => throw new SolicitudInvalidaException("La modalidad no existe o está inactiva."),
        EstadoResultadoEquipo.CodigoDuplicado => throw new EquipoConflictException("Ya existe un equipo con ese código."),
        _ => throw new InvalidOperationException("No se pudo guardar el equipo.")
    };
}

public sealed class ActualizarEquipoHandler(IEquipoRepository equipos)
    : IRequestHandler<ActualizarEquipoCommand, EquipoGestionItem>
{
    public async Task<EquipoGestionItem> Handle(ActualizarEquipoCommand request, CancellationToken cancellationToken)
    {
        if (request.EquipoId <= 0) throw new SolicitudInvalidaException("equipoId debe ser mayor que cero.");
        var datos = CrearEquipoHandler.Validar(request.Codigo, request.Nombre, request.Modalidad, request.Sala, request.Estado);
        var resultado = await equipos.ActualizarAsync(request.EquipoId, datos, cancellationToken);
        if (resultado.Estado == EstadoResultadoEquipo.NoEncontrado) throw new EquipoGestionNoEncontradoException(request.EquipoId);
        return CrearEquipoHandler.Mapear(resultado);
    }
}
