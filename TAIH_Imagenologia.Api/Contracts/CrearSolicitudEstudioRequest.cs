using System.ComponentModel.DataAnnotations;

namespace TAIH_Imagenologia.Api.Contracts;

public sealed class CrearSolicitudEstudioRequest
{
    [Required]
    public SolicitudEstudioData? Data { get; init; }
}

public sealed class SolicitudEstudioData
{
    [Required]
    public string? Type { get; init; }

    [Required]
    public CrearSolicitudEstudioAttributes? Attributes { get; init; }
}

public sealed class CrearSolicitudEstudioAttributes
{
    [Required] public string? ModuloOrigen { get; init; }
    [Required] public string? ClaveOrigen { get; init; }
    public string? FolioReferencia { get; init; }
    [Required] public string? PacienteUuid { get; init; }
    [Required] public string? Estudio { get; init; }
    [Required] public string? Prioridad { get; init; }
    [Required] public string? MedicoSolicitanteUuid { get; init; }
    public string? Indicaciones { get; init; }
}

public sealed record SolicitudEstudioDocument<T>(string Type, T Attributes);
