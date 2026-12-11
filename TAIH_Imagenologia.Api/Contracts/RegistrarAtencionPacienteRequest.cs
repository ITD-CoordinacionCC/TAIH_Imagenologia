namespace TAIH_Imagenologia.Api.Contracts;

public sealed class RegistrarAtencionPacienteRequest
{
    public RegistrarAtencionPacienteData? Data { get; init; }
}

public sealed class RegistrarAtencionPacienteData
{
    public string? Type { get; init; }
    public RegistrarAtencionPacienteAttributes? Attributes { get; init; }
}

public sealed class RegistrarAtencionPacienteAttributes
{
    public bool IdentidadVerificada { get; init; }
    public bool PreparacionConfirmada { get; init; }
    public bool ExplicacionProporcionada { get; init; }
    public bool AsistenciaRequerida { get; init; }
    public bool AsistenciaProporcionada { get; init; }
    public string? Observaciones { get; init; }
    public string? ResponsableId { get; init; }
}
