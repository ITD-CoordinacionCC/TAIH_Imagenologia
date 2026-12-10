namespace TAIH_Imagenologia.Api.Contracts;

public sealed class RegistrarRealizacionEstudioRequest
{
    public RegistrarRealizacionData? Data { get; init; }
}

public sealed class RegistrarRealizacionData
{
    public string? Type { get; init; }
    public RegistrarRealizacionAttributes? Attributes { get; init; }
}

public sealed class RegistrarRealizacionAttributes
{
    public string? AccessionNumber { get; init; }
    public string? DicomStudyInstanceUid { get; init; }
    public string? PacsStudyId { get; init; }
    public string? Observaciones { get; init; }
}
