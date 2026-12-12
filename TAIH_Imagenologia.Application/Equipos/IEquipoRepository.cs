namespace TAIH_Imagenologia.Application.Equipos;

public interface IEquipoRepository
{
    Task<IReadOnlyList<ModalidadEquipoItem>> ListarModalidadesAsync(CancellationToken cancellationToken);
    Task<ResultadoEquipo> CrearAsync(EquipoEdicion equipo, CancellationToken cancellationToken);
    Task<ResultadoEquipo> ActualizarAsync(long equipoId, EquipoEdicion equipo, CancellationToken cancellationToken);
}

public sealed record EquipoEdicion(string Codigo, string Nombre, string Modalidad, string? Sala, string Estado);
public sealed record ModalidadEquipoItem(string Codigo, string Nombre);
public sealed record EquipoGestionItem(long Id, string Codigo, string Nombre, string Modalidad, string NombreModalidad, string? Sala, string Estado);

public enum EstadoResultadoEquipo { Guardado, NoEncontrado, ModalidadNoEncontrada, CodigoDuplicado }
public sealed record ResultadoEquipo(EstadoResultadoEquipo Estado, EquipoGestionItem? Equipo = null);
