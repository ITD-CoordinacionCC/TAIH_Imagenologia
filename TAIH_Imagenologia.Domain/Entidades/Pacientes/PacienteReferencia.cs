namespace TAIH_Imagenologia.Domain.Entidades.Pacientes;

/// <summary>
/// Proyección local mínima para mostrar pacientes referenciados por UUID externo.
/// Expediente Clínico sigue siendo el sistema dueño de los datos del paciente.
/// </summary>
public sealed class PacienteReferencia
{
    public Guid PacienteUuid { get; private set; }
    public string NumeroExpediente { get; private set; } = string.Empty;
    public string NombreCompleto { get; private set; } = string.Empty;

    private PacienteReferencia() { }

    public PacienteReferencia(Guid pacienteUuid, string numeroExpediente, string nombreCompleto)
    {
        PacienteUuid = pacienteUuid;
        NumeroExpediente = numeroExpediente;
        NombreCompleto = nombreCompleto;
    }
}
